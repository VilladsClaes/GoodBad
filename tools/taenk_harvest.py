#!/usr/bin/env python3
"""Harvest the products that Forbrugerrådet Tænk lists in its public tests.

Only the public facts are collected: brand, model, the price stated on the test
page and the link to the test. The test results themselves (scores, verdicts and
review text) sit behind Tænk's paid membership and are not copied.

The script reads the public test index, every test page and the "tidligere
testede produkter" page of each test, and writes a CSV that GoodBad imports.

Usage:
    python tools/taenk_harvest.py data/taenk-products.csv
"""

import csv
import re
import sys
import time
import urllib.error
import urllib.request

BASE = "https://taenk.dk"
INDEX = f"{BASE}/test"
USER_AGENT = "GoodBad product import (personal project; villadsclaes@gmail.com)"
DELAY_SECONDS = 1.0

# Tænk's ten top categories mapped to GoodBad's top categories. Services and
# money products are not physical products, so they are skipped.
CATEGORY_MAP = {
    "boern": "baby-boern",
    "elektronik": "elektronik-computere",
    "ferie-og-fritid": "sport-fitness-outdoor",
    "hus-og-have": "have-udendoers",
    "hvidevarer": "hvidevarer",
    "koekkenudstyr": "koekken-madlavning",
    "mad-og-indkoeb": "mad-drikkevarer-husholdning",
    "sundhed-og-personlig-pleje": "skoenhed-personlig-pleje",
}

CARD_RE = re.compile(r'<article\s+class="product-card.*?</article>', re.S)
BRAND_RE = re.compile(r'class="product-brand[^"]*">\s*(.*?)\s*</h2>', re.S)
MODEL_RE = re.compile(r'class="product-model[^"]*">(.*?)</p>', re.S)
PRICE_RE = re.compile(r'class="lowest-price">(.*?)</strong>', re.S)
LINK_RE = re.compile(r'href="(/test/[^"]+)"')
TITLE_RE = re.compile(r"<h1[^>]*>(.*?)</h1>", re.S)
DATE_RE = re.compile(r"Test udgivet:\s*([0-9]{1,2}\.\s*\w+\s*[0-9]{4})")
TAG_RE = re.compile(r"<[^>]+>")
CATEGORY_URL_RE = re.compile(r"(?:taenk\.dk)?/test/([a-z0-9-]+)")


def clean(value: str) -> str:
    value = TAG_RE.sub(" ", value)
    value = value.replace("&amp;", "&").replace("&quot;", '"').replace("&#230;", "æ")
    value = value.replace("&aelig;", "æ").replace("&oslash;", "ø").replace("&aring;", "å")
    value = value.replace("&#248;", "ø").replace("&#229;", "å").replace("&nbsp;", " ")
    return re.sub(r"\s+", " ", value).strip()


def fetch(url: str) -> str:
    request = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(request, timeout=60) as response:
        return response.read().decode("utf-8", errors="replace")


def test_links(html: str) -> set[str]:
    links = set()
    for href in LINK_RE.findall(html):
        parts = href.strip("/").split("/")
        if len(parts) == 2 and parts[0] == "test" and parts[1] not in CATEGORY_MAP:
            links.add(href)
    return links


def category_of(html: str) -> str | None:
    # The breadcrumb sits in the JSON-LD block and uses absolute URLs.
    for name in CATEGORY_URL_RE.findall(html):
        if name in CATEGORY_MAP:
            return CATEGORY_MAP[name]
    return None


def parse_products(html: str, test_url: str, test_title: str, test_date: str, category: str) -> list[dict]:
    rows = []
    for card in CARD_RE.findall(html):
        brand = clean(BRAND_RE.search(card).group(1)) if BRAND_RE.search(card) else ""
        model = clean(MODEL_RE.search(card).group(1)) if MODEL_RE.search(card) else ""
        price = clean(PRICE_RE.search(card).group(1)) if PRICE_RE.search(card) else ""
        link = LINK_RE.search(card)
        if not (brand or model):
            continue
        rows.append({
            "test_slug": test_url.strip("/").split("/")[-1],
            "test_title": test_title,
            "test_date": test_date,
            "test_url": BASE + test_url,
            "category_slug": category,
            "brand": brand,
            "model": model,
            "price": price.replace("Kr.", "").replace(",", "").strip(),
            "product_url": BASE + link.group(1) if link else "",
        })
    return rows


def main() -> int:
    output = sys.argv[1] if len(sys.argv) > 1 else "taenk-products.csv"
    print(f"Læser {INDEX}")
    tests = sorted(test_links(fetch(INDEX)))
    print(f"Fandt {len(tests)} test")

    rows: list[dict] = []
    seen: set[tuple[str, str]] = set()

    for number, path in enumerate(tests, 1):
        url = BASE + path
        try:
            html = fetch(url)
        except urllib.error.URLError as error:
            print(f"  springer over {path}: {error}")
            continue

        category = category_of(html)
        if category is None:
            print(f"  springer over {path} (ikke et fysisk produkt)")
            continue

        title_match = TITLE_RE.search(html)
        title = clean(title_match.group(1)) if title_match else path
        date_match = DATE_RE.search(html)
        date = clean(date_match.group(1)) if date_match else ""

        pages = [(url, html)]
        older = [href for href in LINK_RE.findall(html) if "tidligere-testede-produkter" in href]
        for older_href in dict.fromkeys(older):
            time.sleep(DELAY_SECONDS)
            try:
                pages.append((BASE + older_href, fetch(BASE + older_href)))
            except urllib.error.URLError as error:
                print(f"  springer over {older_href}: {error}")

        for page_url, page_html in pages:
            for row in parse_products(page_html, path, title, date, category):
                key = (row["brand"].lower(), row["model"].lower())
                if key in seen:
                    continue
                seen.add(key)
                rows.append(row)

        print(f"  [{number}/{len(tests)}] {title}: {len(rows)} produkter i alt")
        time.sleep(DELAY_SECONDS)

    with open(output, "w", newline="", encoding="utf-8") as handle:
        writer = csv.DictWriter(handle, fieldnames=[
            "test_slug", "test_title", "test_date", "test_url", "category_slug",
            "brand", "model", "price", "product_url",
        ])
        writer.writeheader()
        writer.writerows(rows)

    print(f"Skrev {len(rows)} produkter til {output}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
