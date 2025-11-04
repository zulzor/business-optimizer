import os
import re
from typing import Optional

from transformers import pipeline

ENTITY_QUESTIONS: dict[str, str] = {
    "action": "Какое действие было совершено?",
    "item": "Что было куплено или утилизировано?",
    "quantity": "Какое количество?",
    "price": "Какая цена?",
}

_QA_PIPE = None
_CLASSIFIER_PIPE = None


def _should_disable_ai() -> bool:
    return os.getenv("DISABLE_AI", "0") not in (None, "", "0", "false", "False", "FALSE")


def _get_qa_pipe():
    global _QA_PIPE
    if _QA_PIPE is None:
        _QA_PIPE = pipeline("question-answering", model="deepset/xlm-roberta-base-squad2")
    return _QA_PIPE


def _get_classifier_pipe():
    global _CLASSIFIER_PIPE
    if _CLASSIFIER_PIPE is None:
        _CLASSIFIER_PIPE = pipeline("zero-shot-classification", model="facebook/bart-large-mnli")
    return _CLASSIFIER_PIPE


def extract_entities(text: str) -> dict[str, Optional[str]]:
    """Извлекает сущности из текста транзакции."""
    if _should_disable_ai():
        return {"action": None, "item": None, "quantity": 1, "price": None}

    results: dict[str, Optional[str]] = {}

    qa_pipe = _get_qa_pipe()
    for entity, question in ENTITY_QUESTIONS.items():
        prediction = qa_pipe({"question": question, "context": text})
        if prediction.get("score", 0) > 0.1:
            results[entity] = prediction.get("answer")
        else:
            results[entity] = None

    price_text = results.get("price")
    if price_text:
        numbers = re.findall(r"\d+", price_text)
        if numbers:
            results["price"] = int(numbers[0])

    return results


def classify_transaction(text: str, categories: list[str]) -> Optional[str]:
    """Определяет наиболее подходящую категорию для текста транзакции."""
    if not text or not categories:
        return None

    if _should_disable_ai():
        return None

    classifier_pipe = _get_classifier_pipe()
    prediction = classifier_pipe(text, candidate_labels=categories)
    if prediction.get("scores") and prediction["scores"][0] > 0.5:
        return prediction["labels"][0]

    return None
