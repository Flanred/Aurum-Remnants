# Historia zmian

## 0.4.0

- Ceny gemów z Remnantów. Osobne wyceny dla Skill Level 20, Skill bez poziomu oraz Support. W panelu F8 widać datę i liczbę wycen.
- Ceny ofertowe gemów z [PoE2 Oracle](https://github.com/mttzzz/poe2-oracle), kursy walut i pozostałe kategorie z poe.ninja. Tylko ligi dostępne w danym źródle. Sprawdź ligę i poczekaj na dane przed pierwszym skanem.
- Poprawiono odczyt przy pasku przewijania i dolnej krawędzi listy. Dla Verisium Pile pojawia się cena za sztukę poza rankingiem.
- Pobierz **Aurum-Remnants-Setup.exe** lub wybierz F8 → Aktualizacje z GitHuba → Sprawdź teraz. Pliki mają poświadczenie GitHub Actions, brak podpisu Authenticode.

## 0.3.0

- Pobierz **Aurum-Remnants-Setup.exe** i zamknij poprzednią wersję. Instalator doda skrót w menu Start. Profil pozostaje na komputerze.
- Automatyczne aktualizacje z GitHuba przy zamknięciu programu. Opcję można wyłączyć w panelu F8.
- Poświadczenie pochodzenia GitHub Actions oraz kontrola SHA-256. Brak podpisu Authenticode, więc Windows może wyświetlić ostrzeżenie.
- ZIP pozostaje dostępny jako wersja przenośna.

## 0.2.0

- Osobna aplikacja tylko do Remnantów. Domyślnie ceny są widoczne do pierwszego kliknięcia.
- Dodano obsługę rozbieżności OCR w nazwach run i gemów Lineage oraz alternatywnych zapisów poziomu Uncut.
- Sprawdzanie wszystkich 24 kategorii API co pięć minut, ETag, wybór ligi i niezależne korekty.
- Aktualizacje z publicznych GitHub Releases z kontrolą SHA-256, instalowane w osobnym folderze.
