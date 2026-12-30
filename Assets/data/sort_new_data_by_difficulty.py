"""Sort New Data.json from easy to difficult vocabulary."""
import json
import re
from pathlib import Path

DATA_PATH = Path(__file__).with_name("New Data.json")


def count_syllables(word: str) -> int:
    word = re.sub(r"[^a-zA-Z]", "", word.lower())
    if not word:
        return 1
    vowels = "aeiouy"
    count = 0
    prev_vowel = False
    for char in word:
        is_vowel = char in vowels
        if is_vowel and not prev_vowel:
            count += 1
        prev_vowel = is_vowel
    if word.endswith("e") and count > 1:
        count -= 1
    return max(1, count)


def avg_token_length(tokens) -> float:
    if not tokens:
        return 0.0
    return sum(len(t) for t in tokens) / len(tokens)


def difficulty_score(entry: dict) -> tuple:
    """Lower tuple = easier word (sorted first)."""
    word = entry.get("word", "")
    definition = entry.get("definition", "")
    sentence = entry.get("sentence", "")
    synonyms = entry.get("synonyms") or []
    antonyms = entry.get("antonyms") or []

    word_len = len(word)
    syllables = count_syllables(word)
    definition_words = len(definition.split())
    sentence_words = len(sentence.split())
    related = synonyms + antonyms
    related_avg_len = avg_token_length(related)
    related_max_len = max((len(t) for t in related), default=0)

    rare_letters = sum(word.lower().count(c) for c in "qxzj")
    long_word = 1 if word_len >= 10 else 0

    return (
        syllables,
        word_len,
        definition_words,
        sentence_words,
        related_avg_len,
        related_max_len,
        rare_letters,
        long_word,
        word.lower(),
    )


def load_entries() -> list:
    raw = DATA_PATH.read_text(encoding="utf-8")
    # File may use non-breaking spaces (invalid JSON whitespace).
    normalized = raw.replace("\u00a0", " ")
    return json.loads(normalized)


def main() -> None:
    entries = load_entries()

    entries.sort(key=difficulty_score)

    with DATA_PATH.open("w", encoding="utf-8", newline="\n") as f:
        json.dump(entries, f, indent=2, ensure_ascii=False)
        f.write("\n")

    print(f"Sorted {len(entries)} entries in {DATA_PATH.name}")
    print("Easiest:", ", ".join(e["word"] for e in entries[:12]))
    print("Hardest:", ", ".join(e["word"] for e in entries[-12:]))


if __name__ == "__main__":
    main()
