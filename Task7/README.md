# Задание 7 — Аналитика покрытия и качества базы знаний

## Описание

Контрольные вопросы содержатся в файле `golden_questions.txt`.

### Запуск

```bash
cd Task7
python evaluate.py      # прогоняет все вопросы, пишет logs.jsonl
python analyze_logs.py  # выводит аналитику по логу
```

Sequence diagram пайплайна (3 фазы + точки сбоя): [`diagram.md`](diagram.md)

### Схема записи logs.jsonl

Каждая строка — отдельный JSON-объект:

```json
{
  "timestamp": "2025-04-26T14:32:01",
  "query": "Who is Kael Voss and what is his role in the Veil Grid?",
  "type": "known",
  "chunks_found": 3,
  "sources": ["Neo.txt", "Trinity.txt", "Morpheus.txt"],
  "answer_length": 312,
  "is_success": true,
  "answer": "<полный текст ответа бота>"
}
```

Поле `answer` содержит **полный** ответ бота (не обрезанный).

---

### Не полная база знаний

- Удаляем из world.json сущность Jacking-in
- Запускаем `../Task6/update_index.py` — перестраивает индекс FAISS
- Запускаем `evaluate.py` — на 4 последних вопроса бот не должен ответить

![1](img/screen3.png)

- Запускаем `analyze_logs.py` — показывает по каким вопросам бот провалился

![2](img/screen4.png)

### Полная база знаний

- Возвращаем сущность Jacking-in в world.json
- Запускаем `../Task6/update_index.py` — перестраивает индекс FAISS
- Запускаем `evaluate.py` — на все вопросы бот отвечает корректно

![3](img/screen1.png)

- Запускаем `analyze_logs.py` — провальных вопросов нет

![4](img/screen2.png)

