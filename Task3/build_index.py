import argparse
import json
import os
import time
from pathlib import Path

from langchain_community.embeddings import HuggingFaceEmbeddings
from langchain_community.vectorstores import FAISS
from langchain_text_splitters import RecursiveCharacterTextSplitter
from langchain_core.documents import Document

KNOWLEDGE_BASE_DIR = "../data/output/knowledge_base"
FAISS_INDEX_DIR = "../data/faiss_index"


def load_documents(kb_dir: str, only_files: list[str] | None = None) -> list[Document]:
    if only_files is not None:
        file_iter = [Path(f) for f in only_files if Path(f).exists()]
    else:
        file_iter = [p for p in Path(kb_dir).glob("*") if p.suffix in (".txt", ".md")]

    docs = []
    for fpath in file_iter:
        text = fpath.read_text(encoding="utf-8")
        docs.append(Document(
            page_content=text,
            metadata={"source": str(fpath), "filename": fpath.name},
        ))
    return docs


CHUNK_SIZE = 800
CHUNK_OVERLAP = 100


def build_chunks(docs: list[Document]) -> list[Document]:
    splitter = RecursiveCharacterTextSplitter(chunk_size=CHUNK_SIZE, chunk_overlap=CHUNK_OVERLAP)
    chunks = []
    for doc in docs:
        for i, chunk in enumerate(splitter.split_documents([doc])):
            chunk.metadata["chunk_id"] = i
            chunks.append(chunk)
    return chunks


def main():
    parser = argparse.ArgumentParser(description="Построение или обновление FAISS-индекса из документов базы знаний")
    parser.add_argument("--docs-path",  default=KNOWLEDGE_BASE_DIR, help="Папка с исходными документами")
    parser.add_argument("--index-path", default=FAISS_INDEX_DIR,    help="Папка для сохранения FAISS-индекса")
    parser.add_argument("--new-files",  default=None,               help="JSON-файл со списком новых путей для инкрементального обновления")
    parser.add_argument("--incremental", action="store_true",        help="Добавить новые документы в существующий индекс вместо полной перестройки")
    args = parser.parse_args()

    embeddings = HuggingFaceEmbeddings(model_name="sentence-transformers/all-MiniLM-L6-v2")

    new_files: list[str] | None = None
    if args.new_files and Path(args.new_files).exists():
        with open(args.new_files, encoding="utf-8") as f:
            new_files = json.load(f)

    index_exists = (
        Path(args.index_path).exists()
        and Path(args.index_path, "index.faiss").exists()
    )

    if args.incremental and new_files is not None and not new_files:
        if index_exists:
            existing = FAISS.load_local(
                args.index_path, embeddings, allow_dangerous_deserialization=True
            )
            total_size = existing.index.ntotal
        else:
            total_size = 0
        print("Новых документов нет, индекс не изменён")
        print("CHUNKS_ADDED:0")
        print(f"INDEX_SIZE:{total_size}")
    elif args.incremental and new_files and index_exists:
        docs = load_documents(args.docs_path, only_files=new_files)
        print(f"Файлов загружено (новых): {len(docs)}")

        if docs:
            chunks = build_chunks(docs)
            print(f"Чанков создано: {len(chunks)}")

            start = time.time()
            existing = FAISS.load_local(
                args.index_path, embeddings, allow_dangerous_deserialization=True
            )
            new_index = FAISS.from_documents(chunks, embeddings)
            existing.merge_from(new_index)
            os.makedirs(args.index_path, exist_ok=True)
            existing.save_local(args.index_path)
            elapsed = round(time.time() - start, 2)

            total_size = existing.index.ntotal
            print(f"Размер чанка: {CHUNK_SIZE} символов")
            print(f"Перекрытие чанков: {CHUNK_OVERLAP} символов")
            print(f"Размер вектора: {existing.index.d}")
            print(f"Время генерации: {elapsed} сек")
            print(f"Индекс обновлён в: {args.index_path}/")
            print(f"CHUNKS_ADDED:{len(chunks)}")
        else:
            existing = FAISS.load_local(
                args.index_path, embeddings, allow_dangerous_deserialization=True
            )
            total_size = existing.index.ntotal
            print("Новых документов не найдено, индекс не изменён")
            print("CHUNKS_ADDED:0")

        print(f"INDEX_SIZE:{total_size}")
    else:
        docs = load_documents(args.docs_path)
        print(f"Файлов загружено: {len(docs)}")
        for doc in docs:
            print(f"  {doc.metadata['filename']}")

        chunks = build_chunks(docs)
        print(f"Чанков создано: {len(chunks)}")

        if not chunks:
            print("CHUNKS_ADDED:0")
            print("INDEX_SIZE:0")
            return

        start = time.time()
        index = FAISS.from_documents(chunks, embeddings)
        elapsed = round(time.time() - start, 2)

        os.makedirs(args.index_path, exist_ok=True)
        index.save_local(args.index_path)

        total_size = index.index.ntotal
        print(f"Размер чанка: {CHUNK_SIZE} символов")
        print(f"Перекрытие чанков: {CHUNK_OVERLAP} символов")
        print(f"Размер вектора: {index.index.d}")
        print(f"Время генерации: {elapsed} сек")
        print(f"Индекс сохранён в: {args.index_path}/")
        print(f"CHUNKS_ADDED:{len(chunks)}")
        print(f"INDEX_SIZE:{total_size}")

if __name__ == "__main__":
    main()
