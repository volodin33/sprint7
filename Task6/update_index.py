import os
import subprocess
import time
from datetime import datetime
from pathlib import Path

_HERE    = Path(__file__).resolve().parent
_ROOT    = _HERE.parent
_DATA    = _ROOT / "data"

APP_DATA_PATH      = os.environ.get("APP_DATA_PATH",      str(_DATA))
KNOWLEDGE_BASE_DIR = os.environ.get("KNOWLEDGE_BASE_DIR", str(_DATA / "output" / "knowledge_base"))
INDEX_PATH         = os.environ.get("INDEX_PATH",         str(_DATA / "faiss_index"))
INDEX_STATE        = os.environ.get("INDEX_STATE",        str(_DATA / "index_state.json"))

TASK2_PROJECT_PATH = os.environ.get("TASK2_PROJECT_PATH", str(_ROOT / "Task2" / "WorldMaker" / "KnowledgeBaseBuilder"))
TASK3_BUILD_SCRIPT = os.environ.get("TASK3_BUILD_SCRIPT", str(_ROOT / "Task3" / "build_index.py"))
LOG_FILE           = os.environ.get("LOG_FILE",           str(_DATA / "update_log.txt"))

SUBPROCESS_TIMEOUT = 600  # 10 минут


def log(message: str) -> None:
    timestamp = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
    line = f"[{timestamp}] {message}"
    print(line)
    with open(LOG_FILE, "a", encoding="utf-8") as f:
        f.write(line + "\n")


def decode_output(raw: bytes | None) -> str:
    if not raw:
        return ""
    for enc in ("utf-8", "cp1251", "cp1252"):
        try:
            return raw.decode(enc)
        except UnicodeDecodeError:
            continue
    return raw.decode("utf-8", errors="replace")


def parse_stats(stdout: str) -> dict[str, int]:
    stats: dict[str, int] = {}
    for line in stdout.splitlines():
        if ":" in line:
            key, _, value = line.partition(":")
            try:
                stats[key.strip()] = int(value.strip())
            except ValueError:
                pass
    return stats


def run_indexer() -> tuple[bool, dict[str, int]]:
    cmd = [
        "dotnet", "run", "--no-launch-profile", "--project", TASK2_PROJECT_PATH,
        "--",
        "--index-path",  INDEX_PATH,
        "--index-state", INDEX_STATE,
    ]
    env = {**os.environ, "APP_DATA_PATH": APP_DATA_PATH}
    try:
        result = subprocess.run(
            cmd,
            capture_output=True,
            timeout=SUBPROCESS_TIMEOUT,
            env=env,
        )
        stdout = decode_output(result.stdout)
        stderr = decode_output(result.stderr)
        if result.returncode != 0:
            log(f"ОШИБКА: индексатор завершился с кодом {result.returncode}")
            if stderr:
                log(f"STDERR: {stderr.strip().splitlines()[0]}")
            return False, {}
        return True, parse_stats(stdout)
    except subprocess.TimeoutExpired:
        log(f"ОШИБКА: индексатор превысил время ожидания ({SUBPROCESS_TIMEOUT // 60} мин)")
        return False, {}
    except FileNotFoundError:
        log("ОШИБКА: dotnet не найден — убедитесь, что .NET SDK установлен и добавлен в PATH")
        return False, {}


def run_faiss_update(incremental: bool = True) -> dict[str, int]:
    """Шаг 2: запуск build_index.py (Task3) — разбивка на чанки и обновление FAISS."""
    new_files_path = str(Path(INDEX_PATH) / "new_files.json")
    cmd = [
        "python", TASK3_BUILD_SCRIPT,
        "--docs-path",  KNOWLEDGE_BASE_DIR,
        "--index-path", INDEX_PATH,
        "--new-files",  new_files_path,
    ]
    if incremental:
        cmd.append("--incremental")
    try:
        result = subprocess.run(
            cmd,
            capture_output=True,
            timeout=SUBPROCESS_TIMEOUT,
        )
        stdout = decode_output(result.stdout)
        stderr = decode_output(result.stderr)
        if result.returncode != 0:
            log(f"ОШИБКА: обновление FAISS завершилось с кодом {result.returncode}")
            if stderr:
                log(f"STDERR: {stderr.strip().splitlines()[0]}")
            return {}
        return parse_stats(stdout)
    except subprocess.TimeoutExpired:
        log(f"ОШИБКА: обновление FAISS превысило время ожидания ({SUBPROCESS_TIMEOUT // 60} мин)")
        return {}
    except FileNotFoundError:
        log("ОШИБКА: python не найден — убедитесь, что Python установлен и добавлен в PATH")
        return {}


def run_update() -> None:
    start = time.time()
    log("Обновление начато")

    is_fresh_start = not Path(INDEX_STATE).exists()

    # Шаг 1 — конвейер C# (Task2)
    ok, stats = run_indexer()
    if not ok:
        log(f"Обновление завершилось с ошибкой за {time.time() - start:.1f}с")
        with open(LOG_FILE, "a", encoding="utf-8") as f:
            f.write("---\n")
        return

    added      = stats.get("ADDED",       0)
    updated    = stats.get("UPDATED",     0)
    skipped    = stats.get("SKIPPED",     0)
    removed    = stats.get("REMOVED",     0)
    errors     = stats.get("ERRORS",      0)
    files_found = stats.get("FILES_FOUND", 0)

    # Шаг 2 — обновление FAISS через Python (Task3)
    # При удалениях нужна полная перестройка: FAISS не поддерживает удаление векторов,
    # поэтому пересобираем индекс из оставшихся файлов в knowledge_base/.
    chunks_added = 0
    index_size   = 0
    if files_found > 0 or removed > 0:
        incremental  = not is_fresh_start and removed == 0
        faiss_stats  = run_faiss_update(incremental=incremental)
        chunks_added = faiss_stats.get("CHUNKS_ADDED", 0)
        index_size   = faiss_stats.get("INDEX_SIZE",   0)

    elapsed = time.time() - start
    log(
        f"Добавлено: {added} | Обновлено: {updated} | Пропущено: {skipped} | "
        f"Удалено: {removed} | Ошибок: {errors} | "
        f"Чанков добавлено: {chunks_added} | Размер индекса: {index_size}"
    )
    log(f"Обновление завершено за {elapsed:.1f}с")

    with open(LOG_FILE, "a", encoding="utf-8") as f:
        f.write("---\n")


if __name__ == "__main__":
    run_update()
