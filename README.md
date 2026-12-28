# Aurum Remnants

Nakładka do wyceny nagród Runeshape Combinations w Path of Exile 2. Windows 11 x64, monitor główny 1920 × 1080, angielski interfejs gry w oknie bez ramek.

W zakładce **Releases** pobierz paczkę Aurum-Remnants-Win11-x64.zip. Rozpakuj ją w całości. Uruchom Aurum-Remnants.exe, wybierz ligę i poczekaj na dane z poe.ninja.

- **F4** odczytuje widoczną listę nagród jeden raz.
- **Kliknięcie** chowa ceny i anuluje oczekujący wynik.
- **F8** otwiera ustawienia, korekty i aktualizacje.

Ceny sprawdzane są co 5 minut z uwzględnieniem pamięci podręcznej API. Częstotliwość zmian wycen zależy od poe.ninja. Aplikacja nie wysyła obrazów ani poleceń do gry. Weryfikuj nazwy i ilości, szczególnie przy znaku ≈ lub ?. Zobacz [instrukcję](START.txt) i [historię zmian](CHANGELOG.md).

## Budowanie

Na Windows zainstaluj .NET SDK, pakiet docelowy .NET Framework 4.8 i Python 3. Uruchom polecenie **python release.py**. Skrypt pobiera zależności, sprawdza ich SHA-256 i buduje paczkę w folderze out. Wydania testowe nie mają podpisu Authenticode.

## Wydawanie kolejnej wersji

Zaktualizuj stałą VersionString w Source/Update.cs oraz CHANGELOG.md. Zapisz zmiany w głównej gałęzi. Utwórz i wypchnij tag w formacie vX.Y.Z zgodny z VersionString. Workflow sprawdzi numer, zbuduje paczkę i opublikuje wydanie z sumą SHA-256. Klienci sprawdzają najnowsze publiczne wydanie po kliknięciu przycisku w panelu.

Dane ekonomii pochodzą z [poe.ninja](https://poe.ninja/docs/api). Zależności i licencje są opisane w folderze Licenses.

This product isn't affiliated with or endorsed by Grinding Gear Games in any way.
