import sys
import os
sys.path.insert(0, os.path.dirname(__file__))

from rag_bot import RAGBot

QUESTIONS_KNOWN = [
    "Who is Kael Voss?",
    "What is the Veil Grid?",
    "Who is Dran Solus?",
    "What happened during The Iron Conflict?",
    "What is Veil Grid?",
]

QUESTIONS_UNKNOWN = [
    "What is the weather in Corrath?",
    "What is Kael Voss's favorite food?",
    "What programming language is used in the Veil Grid?",
    "Who built the first version of the Veil Grid?",
]

def run():
    print("Загрузка модели и индекса...")
    bot = RAGBot()
    print("Готово!\n")

    print("=" * 60)
    print("ВОПРОСЫ С ОТВЕТОМ (бот должен знать)")
    print("=" * 60)
    for i, q in enumerate(QUESTIONS_KNOWN, 1):
        print(f"\n[{i}] > {q}")
        print("Думаю...\n")
        answer, fewshot = bot.ask(q)
        print(f"[Few-shot пример]\n{fewshot}\n")
        print(answer)
        print("-" * 60)

    print("\n" + "=" * 60)
    print("ВОПРОСЫ БЕЗ ОТВЕТА (бот должен сказать 'не знаю')")
    print("=" * 60)
    for i, q in enumerate(QUESTIONS_UNKNOWN, 1):
        print(f"\n[{i}] > {q}")
        print("Думаю...\n")
        answer, fewshot = bot.ask(q)
        print(f"[Few-shot пример]\n{fewshot}\n")
        print(answer)
        print("-" * 60)

if __name__ == "__main__":
    run()
