import json
from collections import Counter
from pathlib import Path


def load_logs(filepath: Path) -> list[dict]:
    logs = []
    with open(filepath, encoding="utf-8") as f:
        for line in f:
            line = line.strip()
            if line:
                logs.append(json.loads(line))
    return logs


def main():
    log_path = Path(__file__).parent / "logs.jsonl"
    logs = load_logs(log_path)

    total = len(logs)
    success = sum(1 for l in logs if l["is_success"])
    known_logs = [l for l in logs if l["type"] == "known"]
    unknown_logs = [l for l in logs if l["type"] == "unknown"]
    known_success = sum(1 for l in known_logs if l["is_success"])
    unknown_success = sum(1 for l in unknown_logs if l["is_success"])

    overall_acc = success / total * 100 if total else 0
    known_acc = known_success / len(known_logs) * 100 if known_logs else 0
    unknown_acc = unknown_success / len(unknown_logs) * 100 if unknown_logs else 0

    print("=== Анализ логов RAG-бота ===\n")
    print(f"Общая точность: {overall_acc:.1f}% ({success}/{total})")
    print(f"  known:   {known_acc:.1f}% ({known_success}/{len(known_logs)})")
    print(f"  unknown: {unknown_acc:.1f}% ({unknown_success}/{len(unknown_logs)})")

    source_counter = Counter()
    for l in logs:
        for src in l["sources"]:
            source_counter[src] += 1

    print("\nТоп источников (по частоте в чанках):")
    for rank, (src, count) in enumerate(source_counter.most_common(5), 1):
        unit = "раз" if count % 10 != 1 or count % 100 == 11 else "раз"
        print(f"  {rank}. {src:<20} — {count} {unit}")

    failed = [l for l in logs if not l["is_success"]]
    print("\nПровальные вопросы:")
    if not failed:
        print("  Нет провальных вопросов.")
    else:
        for l in failed:
            print(f"  [{l['type']}] {l['query']}")
            print(f"          chunks_found={l['chunks_found']}, answer_length={l['answer_length']}")

    print("\nПробелы в базе знаний:")
    gaps = []
    for l in logs:
        if not l["is_success"]:
            topic = l["query"][:60]
            if l["chunks_found"] > 0 and l["answer_length"] < 50:
                gaps.append(f'  - Тема "{topic}" слабо покрыта: короткий ответ при наличии чанков')
            elif l["chunks_found"] == 0:
                gaps.append(f'  - Тема "{topic}" не покрыта: чанки не найдены')
            else:
                gaps.append(f'  - Тема "{topic}" не раскрыта: ответ содержит «не знаю»')
    if gaps:
        for g in gaps:
            print(g)
    else:
        print("  Явных пробелов не обнаружено.")


if __name__ == "__main__":
    main()
