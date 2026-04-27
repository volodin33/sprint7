import argparse
from rag_bot import RAGBot


def main():
    parser = argparse.ArgumentParser(description="QuantumForge RAG-бот")
    parser.add_argument(
        "--unsafe",
        action="store_true",
        default=False,
        help="Отключить защиту от prompt injection",
    )
    args = parser.parse_args()

    safe = not args.unsafe
    mode_label = "ЗАЩИТА ВКЛЮЧЕНА" if safe else "⚠️  ЗАЩИТА ОТКЛЮЧЕНА"
    print(f"=== QuantumForge RAG-бот [{mode_label}] ===")
    print("Загрузка модели и индекса...")
    bot = RAGBot(safe_mode=safe)
    print("Готово! Задайте вопрос (exit / quit / выход для выхода).\n")

    while True:
        query = input("> ").strip()
        if not query:
            continue
        if query.lower() in ("exit", "quit", "выход"):
            print("До свидания!")
            break
        print("\nДумаю...\n")
        answer, fewshot = bot.ask(query)
        print(f"[Few-shot пример]\n{fewshot}\n")
        print(f"{answer}\n")


if __name__ == "__main__":
    main()
