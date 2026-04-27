## Задание 3 — Построение FAISS-индекса

Смотри `../Task3/README.md`. Готовый индекс хранится в `../data/faiss_index/`.

---

## Задание 4 — RAG-бот с YandexGPT

### Стек

| Компонент    | Решение                                    |
|--------------|--------------------------------------------|
| Эмбеддинги   | sentence-transformers/all-MiniLM-L6-v2     |
| Векторная БД | FAISS (существующий индекс из Задания 3)   |
| LLM          | YandexGPT Lite                             |
| API-клиент   | requests (прямые HTTP-вызовы)              |
| Промптинг    | Few-shot (динамический) + Chain-of-Thought |
| Интерфейс    | REPL (консоль)                             |

### Настройка `.env`

В файле `.env`

```
YANDEX_API_KEY=<API-ключ>
FOLDER_ID=<folder id>
```

### Установка зависимостей

```bash
pip install -r requirements.txt
```

### Запуск бота

```bash
python repl.py
```

### Примеры диалогов (из run_tests.py)

**Бот знает ответ:**
![Скриншот](img/screen1.png)


**Бот не знает ответа:**
![Скриншот](img/screen2.png)

