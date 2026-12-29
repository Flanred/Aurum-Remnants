# Aurum Remnants

Nakładka do wyceny nagród Runeshape Combinations w Path of Exile 2. Windows 11 x64, monitor główny 1920 × 1080, angielski interfejs gry w oknie bez ramek.

## [Pobierz instalator Windows 11 x64](https://github.com/Flanred/Aurum-Remnants/releases/latest/download/Aurum-Remnants-Setup.exe)

Zamknij poprzednią wersję Aurum, także w zasobniku. Uruchom **Aurum-Remnants-Setup.exe**. Po instalacji otwórz **Aurum Remnants** z menu Start. Wybierz ligę i poczekaj na dane z poe.ninja. Ustawienia poprzedniej wersji zostają na komputerze.

Instalator działa na koncie bieżącego użytkownika. Program można usunąć w Ustawieniach Windows w sekcji Aplikacje → Zainstalowane aplikacje. ZIP to opcja przenośna z ręcznym sprawdzaniem aktualizacji.

- **F4** odczytuje widoczną listę nagród jeden raz.
- **Kliknięcie** chowa ceny i anuluje oczekujący wynik.
- **F8** otwiera ustawienia, korekty i aktualizacje.

Ceny sprawdzane są co 5 minut z uwzględnieniem pamięci podręcznej API. Częstotliwość zmian wycen zależy od poe.ninja. Aplikacja nie wysyła obrazów ani poleceń do gry. Weryfikuj nazwy i ilości, szczególnie przy znaku ≈ lub ?. Zobacz [instrukcję](START.txt) i [historię zmian](CHANGELOG.md).

## Aktualizacje i weryfikacja

Wersja z instalatora sprawdza GitHub Releases przy starcie i co 6 godzin. Pobiera nowszą stabilną wersję w tle i uruchamia instalator przy zamknięciu programu. Ukrycie panelu klawiszem F8 zostawia Aurum włączone. W panelu „Aktualizacje z GitHuba” możesz wyłączyć automat lub wybrać wcześniejszą instalację.

GitHub Actions generuje i sprawdza poświadczenie pochodzenia programu, instalatora i ZIP przed publikacją. Program po stronie Windows sprawdza repozytorium Flanred/Aurum-Remnants, konto GitHub Actions, numer wersji, adres instalatora i SHA-256 z API GitHuba. Ponownie liczy SHA-256 tuż przed uruchomieniem. Nie wykonuje lokalnej weryfikacji podpisu Sigstore. Poświadczenie można sprawdzić samodzielnie przez GitHub CLI.

    gh attestation verify Aurum-Remnants-Setup.exe --repo Flanred/Aurum-Remnants

Pliki nie mają podpisu Authenticode. SmartScreen może pokazać ostrzeżenie. Pozostaw włączone zabezpieczenia systemu.

## Budowanie i publikacja

Na Windows zainstaluj .NET SDK, pakiet docelowy .NET Framework 4.8, Python 3 i Inno Setup 6.7.4. Uruchom **python release.py**. Skrypt sprawdza SHA-256 zależności i buduje paczki w folderze out.

Przy następnym wydaniu zwiększ VersionString w Source/Update.cs, zaktualizuj CHANGELOG.md i zapisz zmiany na main. W Actions → Windows release wybierz Run workflow na main lub wypchnij zgodny tag vX.Y.Z. Workflow testuje instalator i mechanizm aktualizacji na Windows, sprawdza pochodzenie artefaktów i publikuje nowe wydanie. Zachowuje dotychczasowe wydania.

Dane ekonomii pochodzą z [poe.ninja](https://poe.ninja/docs/api). Zależności i licencje są opisane w folderze Licenses.

This product isn't affiliated with or endorsed by Grinding Gear Games in any way.
