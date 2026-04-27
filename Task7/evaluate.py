import json
import sys
from datetime import datetime
from pathlib import Path

from dotenv import load_dotenv

load_dotenv(Path(__file__).parent.parent / "Task4" / ".env")

sys.path.insert(0, str(Path(__file__).parent.parent / "Task4"))
from rag_bot import RAGBot


def parse_questions(filepath: Path) -> list[dict]:
    questions = []
    current = {}
    with open(filepath, encoding="utf-8") as f:
        for line in f:
            line = line.rstrip()
            if line.startswith("#"):
                continue
            if not line:
                if "Q" in current and "EXPECTED" in current and "TYPE" in current:
                    questions.append(current)
                    current = {}
                continue
            if line.startswith("Q: "):
                current["Q"] = line[3:]
            elif line.startswith("EXPECTED: "):
                current["EXPECTED"] = line[10:]
            elif line.startswith("TYPE: "):
                current["TYPE"] = line[6:]
    if "Q" in current and "EXPECTED" in current and "TYPE" in current:
        questions.append(current)
    return questions


FAILURE_MARKERS = [
    "не знаю",
    "нет прямого ответа",
    "нет прямого объяснения",
    "нет ответа",
    "нет информации",
    "информация отсутствует",
    "не удалось найти",
    "контекст не содержит",
    "не представляется возможным",
    "не могу ответить",
]


def evaluate_success(answer: str, question_type: str) -> bool:
    lower = answer.lower()
    return not any(m in lower for m in FAILURE_MARKERS) and len(answer) > 50


def main():
    print("Загрузка модели и индекса...")
    bot = RAGBot(safe_mode=True)

    questions_path = Path(__file__).parent / "golden_questions.txt"
    questions = parse_questions(questions_path)
    total = len(questions)
    print(f"Запуск оценки: {total} вопросов\n")

    success_count = 0
    known_success = 0
    known_total = 0
    unknown_success = 0
    unknown_total = 0

    log_path = Path(__file__).parent / "logs.jsonl"
    with open(log_path, "w", encoding="utf-8") as log_file:
        for i, q in enumerate(questions, 1):
            query = q["Q"]
            qtype = q["TYPE"]

            docs = bot.search_index(query)
            answer, fewshot = bot.ask(query)

            is_success = evaluate_success(answer, qtype)

            if is_success:
                success_count += 1
            if qtype == "known":
                known_total += 1
                if is_success:
                    known_success += 1
            else:
                unknown_total += 1
                if is_success:
                    unknown_success += 1

            sources = [Path(doc.metadata.get("source", "unknown")).name for doc in docs]
            entry = {
                "timestamp": datetime.now().strftime("%Y-%m-%dT%H:%M:%S"),
                "query": query,
                "type": qtype,
                "chunks_found": len(docs),
                "sources": sources,
                "answer_length": len(answer),
                "is_success": is_success,
                "answer": answer,
            }
            log_file.write(json.dumps(entry, ensure_ascii=False) + "\n")

            status = "SUCCESS" if is_success else "FAIL"
            preview = query[:40] + "..." if len(query) > 40 else query
            print(f"[{i:02d}/{total}] {preview:<45} -> {status}")

    accuracy = success_count / total * 100 if total else 0
    known_acc = known_success / known_total * 100 if known_total else 0
    unknown_acc = unknown_success / unknown_total * 100 if unknown_total else 0

    print(f"\nРезультаты:")
    print(f"  Всего вопросов : {total}")
    print(f"  Успешных       : {success_count}")
    print(f"  Провальных     : {total - success_count}")
    print(f"  Точность       : {accuracy:.1f}%")
    print(f"  known точность : {known_acc:.1f}% ({known_success}/{known_total})")
    print(f"  unknown точность: {unknown_acc:.1f}% ({unknown_success}/{unknown_total})")
    print(f"\nЛог сохранён: logs.jsonl")


if __name__ == "__main__":
    main()
