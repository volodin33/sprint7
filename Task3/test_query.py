import argparse

from langchain_huggingface import HuggingFaceEmbeddings
from langchain_community.vectorstores import FAISS

FAISS_INDEX_DIR = "../data/faiss_index"

QUERIES = [
    "Who is Kael Voss?",
    "What is Veil Grid?",
    "What happened during The Iron Conflict?",
    "What is the process of Syncing and what equipment does it require?"
]

def main():
    parser = argparse.ArgumentParser(description="Тестовый поиск по FAISS-индексу")
    parser.add_argument("--index-path", default=FAISS_INDEX_DIR, help="Папка с FAISS-индексом")
    args = parser.parse_args()

    embeddings = HuggingFaceEmbeddings(model_name="sentence-transformers/all-MiniLM-L6-v2")
    index = FAISS.load_local(args.index_path, embeddings, allow_dangerous_deserialization=True)

    for query in QUERIES:
        print(f"\n{'='*60}")
        print(f"Запрос: {query}")
        print("=" * 60)
        results = index.similarity_search(query, k=3)
        for rank, doc in enumerate(results, 1):
            filename = doc.metadata.get("filename", "unknown")
            snippet = doc.page_content[:200].replace("\n", " ")
            print(f"[{rank}] {filename}")
            print(f"    {snippet}...")

if __name__ == "__main__":
    main()
