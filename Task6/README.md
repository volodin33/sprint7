# Задание 6 — Автоматическое обновление базы знаний

## Компоненты
- **update_index.py (Python)**: оркестратор
- **KnowledgeBaseBuilder (C#, ../Task2)**: загрузка из  Wikipedia сущностей опмсанных в `world.json`, очитска и экспорт `.txt`файлов
- **build_index.py (Python, ../Task3)** — чанкинг текстов, векторизация, обновление FAISS-индекса

---

## Архитектура пайплайна

```
cron / scheduler
       ↓
update_index.py  (оркестратор)
       │
       ├─ [Шаг 1] subprocess: dotnet run KnowledgeBaseBuilder
       │         ├─ читает world.json (желаемое состояние)
       │         ├─ читает index_state.json (фактическое состояние)
       │         ├─ вычисляет diff → Add / Update / Skip / Remove
       │         ├─ загружает Wikipedia для Add/Update сущностей
       │         ├─ экспортирует .txt в data/output/knowledge_base/
       │         ├─ записывает data/faiss_index/new_files.json
       │         ├─ обновляет index_state.json
       │         └─ stdout: ADDED:N UPDATED:N SKIPPED:N REMOVED:N FILES_FOUND:N ERRORS:N
       │
       ├─ [Шаг 2] subprocess: python build_index.py (только если FILES_FOUND > 0 или REMOVED > 0)
       │         ├─ читает new_files.json (список новых/обновлённых файлов)
       │         ├─ чанкит тексты и строит эмбеддинги
       │         ├─ обновляет FAISS-индекс (инкрементально или полная перестройка)
       │         └─ stdout: CHUNKS_ADDED:N INDEX_SIZE:N
       │
       └─ пишет update_log.txt (append-режим)
```



## Запуск

### Вручную

```bash
python update_index.py
```

## Структура файлов

```
sprint7/
├── Task6/
│   └── update_index.py        		# оркестратор
│
├── Task2/WorldMaker/KnowledgeBaseBuilder/   # C#-индексатор
├── Task3/build_index.py                     # Python FAISS-билдер
│
└── data/
    ├── world.json                           # список сущностей (желаемое состояние)
    ├── index_state.json                     # реестр состояния (факт)
    ├── update_log.txt                       # лог запусков
    ├── faiss_index/                         # FAISS-индекс + new_files.json
    └── output/knowledge_base/              # экспортированные .txt файлы
```

---

## Тестирование

1. Добавить новое имя сущности в `data/world.json`
2. Запустить `python update_index.py`
3. В `update_log.txt` должна появиться запись с `Добавлено: 1` и `Чанков добавлено > 0`
4. Повторный запуск — `Пропущено: N`, `Чанков добавлено: 0` (идемпотентность)
5. Удалить сущность из `world.json`, запустить — `Удалено: 1`, полная перестройка FAISS
