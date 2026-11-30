# Wentylacja — kanały HVAC w AutoCAD

Wtyczka do **AutoCAD 2024, 2025 i 2026** dla kosztorysanta instalacji wentylacyjnych. Rysuje kanały i kształtki w 2D, opisuje je wymiarem, przepływem i prędkością, a potem zbiera zestawienie długości i powierzchni blachy do przedmiaru (KNR).

Wymiary podaje się w milimetrach (`400x200`, `Ø250`). Długość w zestawieniu jest w metrach, powierzchnia w metrach kwadratowych.

## Szybki start

1. Rozpakuj `Wentylacja.bundle.zip` tak, aby powstał katalog  
   `%APPDATA%\Autodesk\ApplicationPlugins\Wentylacja.bundle`.
2. Uruchom ponownie AutoCAD. Jedna paczka ładuje się w 2024 (R24.3), 2025 i 2026.
3. Wpisz `WENT` — otworzy się paleta. Ustaw system (np. nawiew `N1`), wymiar i przepływ.
4. Wpisz `KANALP`, klikaj kolejne punkty osi i zakończ Enterem.

Jeśli AutoCAD nie ładuje wtyczki, dopisz katalog paczki do zaufanych ścieżek (niżej).

## Wymagania

- Windows 64-bit
- AutoCAD 2024 (R24.0–R24.3, .NET Framework 4.8), AutoCAD 2025 (R25.0) albo AutoCAD 2026 (R25.1, .NET 8). Działa też na pionowych nakładkach tego samego jądra (`AutoCAD*`)
- Osobny runtime nie jest potrzebny: 2024 ma .NET Framework 4.8, 2025 i 2026 mają .NET 8

Nie działa w AutoCAD LT, w AutoCAD 2023 i starszych ani w AutoCAD 2027 (.NET 10).

## Instalacja

### Autoload — paczka `.bundle`

Po rozpakowaniu układ musi być dokładnie taki:

```text
%APPDATA%\Autodesk\ApplicationPlugins\Wentylacja.bundle\
  PackageContents.xml
  Contents\
    2024\
      Wentylacja.dll          (.NET Framework 4.8, serie R24.0–R24.3)
      Wentylacja.Core.dll
    2025\
      Wentylacja.dll          (.NET 8, serie R25.0–R25.1, czyli 2025 i 2026)
      Wentylacja.Core.dll
      Wentylacja.deps.json
```

`%APPDATA%` to zwykle `C:\Users\<konto>\AppData\Roaming`. AutoCAD przy starcie sam wybiera wpis z `PackageContents.xml` pasujący do swojej serii (`LoadOnAutoCADStartup`).

Jeśli wcześniej leżała tu paczka tylko dla 2025 (pliki bezpośrednio w `Contents\`, `SeriesMin="R25.0"`), zastąp cały katalog `Wentylacja.bundle`. Stary `PackageContents.xml` nie załaduje się w AutoCAD 2024 i polecenie `WENT` zostanie nierozpoznane.

### NETLOAD

AutoCAD 2024: wskaż `Contents\2024\Wentylacja.dll`. Obok musi leżeć `Wentylacja.Core.dll`.

AutoCAD 2025 i 2026: wskaż `Contents\2025\Wentylacja.dll`. Obok muszą leżeć `Wentylacja.Core.dll` i `Wentylacja.deps.json`.

Katalogi wynikowe kompilacji to `src\Wentylacja.Plugin\bin\Release\net48` oraz `net8.0-windows`.

### Zaufane ścieżki

Gdy wczytywanie jest blokowane:

```text
POLECENIE: OPcje → Pliki → Zaufane lokalizacje
```

albo w linii poleceń:

```text
SECURELOAD
0
```

`0` wyłącza sprawdzanie zaufania dla wszystkich wtyczek. Bezpieczniej dodać sam katalog `Wentylacja.bundle` (i `Contents`) do `TRUSTEDPATHS`. Po zmianie uruchom AutoCAD ponownie.

W linii poleceń powinno pojawić się: `Wentylacja 1.1: WENT — paleta...`.

## Polecenia

| Polecenie | Działanie |
| --- | --- |
| `WENT` | Paleta ustawień (kształt, wymiar, system, przepływ) |
| `WENTPOMOC` | Lista poleceń w linii poleceń |
| `KANAL` | Ciąg kanału według kształtu ustawionego na palecie |
| `KANALP` | Ciąg prostokątny, wymiar `szerokość x wysokość` w mm |
| `KANALO` | Ciąg okrągły, średnica w mm |
| `KOLANO` | Kolano 90° albo 45°, w lewo lub w prawo, z promieniem osi |
| `TROJNIK` | Trójnik: przewód główny i odgałęzienie |
| `REDUKCJA` | Redukcja prostokąt–prostokąt, koło–koło albo przejście prostokąt–koło |
| `ZASLEPKA` | Zaślepka na końcu kanału |
| `ZESTAWIENIE` | Zestawienie klasyczne w linii poleceń |
| `WENTCSV` | Eksport klasyczny do CSV |
| `WENTWAR` | Założenie warstw bieżącego systemu |
| `WENTKATALOG` | Katalog elementów — klik wstawia element |
| `WSTAW` | Okno wymiaru i widoku, potem element na kursorze |
| `SR` | Projektowanie po ścieżce, kanał okrągły |
| `PR` | Projektowanie po ścieżce, kanał prostokątny |
| `OPISPRZESUN` | Przesuwa opis i go zamraża |
| `OPISZAMROZ` / `OPISODMROZ` | Zamraża albo odblokowuje opisy |
| `EDYCJA` | Zmiana rozmiaru, numeru, widoku i liczenia |
| `EDYCJAGRUPA` | To samo dla wielu elementów |
| `DOPASUJ` | Dopasowuje sąsiedni kanał do kształtki |
| `ELEMENTWLASNY` | Własna geometria jako element sieci |
| `OBLICZ` | Rozpływ i straty ciśnienia, tabela wyników |
| `SPRAWDZ` | Strata elementu i narastająco od wentylatora |
| `ZESTTAB` | Tabela zestawienia w rysunku (klasyczne, KNR, producent, szczegółowe, z rysunkami) |

Podczas ścieżki `SR`/`PR` słowo `Zmien` otwiera okno rozmiaru w trakcie wskazywania punktów (odpowiednik menu prawego przycisku).

## Krótki przebieg pracy

1. `WENT` — system, przepływ domyślny, promień kolan.
2. `WENTKATALOG` — wybierz wentylator, kanał, kształtkę, kratkę, przepustnicę, tłumik, filtr albo nagrzewnicę. W oknie ustaw wymiar z szeregu, widok (rzut, bok, przekrój) i symbol montażowy. Element wisi na kursorze.
3. Albo `SR` / `PR` — kolejne punkty. Program wstawia odcinki o właściwej długości i kolana o kącie załamania.
4. `EDYCJA` zmienia istniejący element. Nieliczalny w zestawieniu rysuje się na szaro. `DOPASUJ` skraca lub wydłuża sąsiedni kanał i przejmuje przekrój kształtki.
5. Na kratkach wpisz wymagany przepływ. `OBLICZ` idzie od wentylatora po połączeniach, liczy przepływy, prędkości, tarcie (Darcy–Weisbach, Colebrook; prostokąt przez średnicę równoważną) i straty miejscowe zeta, w tym stopień otwarcia przepustnicy. Wskazuje gałąź krytyczną i niedobory.
6. `ZESTTAB` i słowo `Knr` wstawia tabelę: kanały wg pasm obwodu albo średnicy (m²), kształtki w sztukach. `Rysunki` dodaje małe szkice kształtek prostokątnych z wymiarami a i b.

Baza elementów jest ogólna (szeregi PN-EN, producent „ogólny”). Nie zawiera bibliotek producentów.

Podczas rysowania ciągu (`KANAL`, `KANALP`, `KANALO`) pierwszy punkt przyjmuje słowa bez polskich znaków:

`Szerokosc` `System` `Przeplyw` `Promien` `Os` `Etykiety`

Enter na kolejnym punkcie kończy ciąg. Esc przerywa polecenie. Promień `0` daje ostry narożnik (przecięcie dwóch linii odsuniętych). Promień większy od połowy szerokości w rzucie wstawia łuk kolana.

## Paleta i wstążka

Paleta **Wentylacja** trzyma ustawienia między poleceniami i zapisuje je w `%APPDATA%\Wentylacja\ustawienia.json`.

- Kształt, typowy przekrój prostokątny i typoszereg średnic okrągłych: 100, 125, 160, 200, 250, 315, 400, 500, 630, 800, 1000. Inna średnica też jest rysowana — paleta tylko ostrzega.
- System: oznaczenie (`N1`, `W1`, `EF1` albo własne), rodzaj i kolor ACI.
- Przyciski skrótów: nawiew N1, wywiew W1, wyciąg EF1.
- Przepływ w m³/h. Puste pole oznacza brak przepływu. Podgląd pokazuje prędkość.
- Promień osi kolana, kąt 90/45, zwrot, jednostka rysunku, wysokość tekstu.
- Drugi wymiar jest używany przez `REDUKCJA` i `TROJNIK`.

Przyciski na dole palety uruchamiają te same polecenia.

Wstążka ma kartę **Wentylacja** (kanały, kształtki, zestawienie). Pojawia się, gdy włączony jest obszar roboczy ze wstążką. W klasycznym interfejsie zostają polecenia i paleta.

## Warstwy i kolory

System tworzy warstwę i nadaje jej kolor **przy pierwszym założeniu**. Późniejsza zmiana koloru na palecie nie przestawia już istniejącej warstwy — dzięki temu ręczna korekta w menedżerze warstw zostaje.

| Rodzaj | Przykład | Warstwa | Kolor ACI |
| --- | --- | --- | --- |
| Nawiew | `N1` | `WENT_N1` | 5 (niebieski) |
| Wywiew | `W1` | `WENT_W1` | 1 (czerwony) |
| Wyciąg | `EF1` | `WENT_EF1` | 30 (pomarańczowy) |
| Inne | `S1` | `WENT_S1` | 7 (biały/czarny) |

Dodatkowo:

- `WENT_<SYSTEM>_OS` — oś, kolor 8, typ linii `CENTER` jeśli da się wczytać `acadiso.lin` albo `acad.lin`
- `WENT_<SYSTEM>_OPIS` — teksty, kolor 7

Znaki niedozwolone w nazwie warstwy są zamieniane na `_`.

## Jak liczone są ilości

Każdy element dostaje dane w XData aplikacji `WENTYLACJA` oraz, na elemencie nośnym ilości, rekord XRecord o tej samej nazwie. Zestawienie czyta obszar modelu i arkusze (nie bloki i nie odnośniki). Liczy tylko obiekty z rolą `QTY` — jedna sztuka na narysowany element, bez podwójnego liczenia ścianek i opisu. Rysowanie trafia do bieżącej przestrzeni: modelu albo arkusza, w którym wskazujesz punkty.

Długość jest długością **osi**:

- promień > 0 — oś idzie łukiem kolana
- promień = 0 — oś idzie przez wierzchołek
- trójnik — oś główna plus odgałęzienie mierzone od ścianki przewodu głównego do końca
- zaślepka — długość 0

Powierzchnia do przedmiaru (obwód nominalny, bez naddatków na zakłady i łączenia):

| Element | Powierzchnia |
| --- | --- |
| Kanał i kolano prostokątne | `2·(a+b)·L` |
| Kanał i kolano okrągłe | `π·d·L` |
| Redukcja | średnia obwodów końców razy długość |
| Przejście prostokąt–koło | `(2·(a+b) + π·d) / 2 · L` |
| Trójnik | obwód główny·L główna + obwód odgałęzienia·L odgałęzienia |
| Zaślepka prostokątna | `a·b` |
| Zaślepka okrągła | `π·d²/4` |

`a`, `b`, `d` i `L` w metrach. Wymiary wpisane w mm są przeliczane.

Prędkość, gdy podano przepływ `Q` w m³/h i przekrój jest jednoznaczny (kanał, kolano, przewód główny trójnika):

```text
v [m/s] = Q / (3600 · A)
```

`A` to pole przekroju w m². Redukcja i zaślepka nie dostają jednej prędkości. Przepływ na trójniku nie jest rozdzielany — prędkość dotyczy przewodu głównego.

Jednostka rysunku (paleta: mm, cm albo m) przelicza tylko geometrię i długość. Wymiary nominalne zawsze są w mm. Domyślnie 1 jednostka rysunku = 1 mm. Wysokość tekstu też jest w mm (domyślnie 150).

CSV (`WENTCSV`):

- separator: średnik
- przecinek dziesiętny
- UTF-8 z BOM (Excel po polsku)
- końce wierszy CRLF
- wiersz `RAZEM`
- pole zaczynające się od `=`, `+`, `-` albo `@` dostaje apostrof, żeby Excel nie traktował go jak formuły

## Budowanie

Potrzebny jest pakiet [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). AutoCAD na maszynie budującej nie jest potrzebny.

```text
dotnet build Wentylacja.sln -c Release
dotnet test Wentylacja.sln -c Release --no-build
```

Wynik:

- `artifacts\Wentylacja.bundle\`
- `artifacts\Wentylacja.bundle.zip`

Biblioteka `Wentylacja.Core` jest budowana jako `netstandard2.0` (dla AutoCAD 2024) i `net8.0` (dla testów oraz AutoCAD 2025/2026). Wtyczka jest budowana dwa razy: `net48` i `net8.0-windows`.

Referencje `AcCoreMgd`, `AcDbMgd` i `AcMgd` pochodzą z pakietów NuGet Autodesk:

| AutoCAD | Framework | Pakiet | Katalog w paczce |
| --- | --- | --- | --- |
| 2024 (R24.3) | .NET Framework 4.8 | `AutoCAD.NET` **24.3.0** (zestawy `net47`, zgodne z 4.8) | `Contents\2024` |
| 2025 i 2026 | .NET 8 | `AutoCAD.NET` **25.0.1** | `Contents\2025` |

Pakiet 24.3.0 wciąga `AutoCAD.NET.Core` i `AutoCAD.NET.Model` 24.3.0 (`AcCoreMgd`, `AcDbMgd`) oraz `AcMgd`, `AcWindows` (paleta) i `AdWindows` (wstążka). Wersja 2025/2026 jest zablokowana na `25.0.1`. Nie podnoś jej do `25.0.2` ani `25.1.1`: te paczki zostały przebudowane pod **.NET 10**. AutoCAD 2026 jest wydaniem binarnie zgodnym z 2025, dlatego jedna biblioteka `net8.0` obejmuje obie.

Zamiast NuGet można wskazać katalog instalacji:

```text
dotnet build src\Wentylacja.Plugin\Wentylacja.Plugin.csproj -c Release -p:AcadRef2024="C:\Program Files\Autodesk\AutoCAD 2024" -p:AcadRef2025="C:\Program Files\Autodesk\AutoCAD 2025"
```

`AcadRef` bez numeru nadal oznacza katalog AutoCAD 2025/2026. W katalogu muszą być `AcCoreMgd.dll`, `AcDbMgd.dll`, `AcMgd.dll`, `AcWindows.dll` i `AdWindows.dll`. Nie są kopiowane do wyniku.

DLL referencyjne AutoCAD nie trafiają do paczki. `Wentylacja.deps.json` jest tylko w `Contents\2025` i wymienia wyłącznie `Wentylacja.Core`, żeby loader .NET 8 nie szukał pakietów NuGet na komputerze użytkownika. Wariant 2024 to dwa pliki DLL, bez `deps.json`.

GitHub Actions (`.github/workflows/build.yml`) na `windows-latest` buduje oba warianty, odpala testy i wystawia ZIP paczki. Wypchnięcie tagu `v*` tworzy wydanie GitHub.

## Testy

Logika bez AutoCAD jest w projekcie `Wentylacja.Core`: geometria osi i ścianek, kolana, trójniki, redukcje, typoszereg, prędkość, powierzchnia, grupowanie zestawienia, CSV i zapis XData. Testy (`Wentylacja.Core.Tests`) uruchamiają się na zwykłym .NET 8, także na Linuxie.

Sam rysunek w AutoCAD (paleta, wstążka, `NETLOAD`) nie jest odpalany na serwerze budującym — nie ma tam AutoCAD.

## Ograniczenia

- Tylko symbole 2D. Nie ma brył, kolizji ani automatycznego łączenia z istniejącym kanałem.
- Długość i powierzchnia są zapisywane w chwili rysowania. Rozciąganie uchwytami nie przelicza zestawienia — element trzeba narysować ponownie.
- Zestawienie obejmuje model i arkusze. Pomija bloki, odnośniki i elementy rozbite tak, że zniknął nośnik ilości.
- Powierzchnia jest obwodem nominalnym razy długość osi (albo średnim obwodem dla redukcji). To przedmiar, nie rozwinięcie blachy z zakładami, ramkami i kołnierzami.
- Bardzo ostry łuk albo promień mniejszy niż połowa szerokości w rzucie zamienia się w ostry narożnik. Krótki odcinek potrafi skrócić promień, żeby kolana się zmieściły. Samoprzecięcia trasy nie są naprawiane.
- Kształtki są schematyczne, nie z katalogu producenta.
- Jeden opis na element, nie na każdy odcinek.
- Przepływ na trójniku nie dzieli się na gałęzie.
- Typ linii `CENTER` jest używany tylko wtedy, gdy AutoCAD znajdzie plik wzorów. W przeciwnym razie oś jest ciągła.
- Wstążka wymaga obszaru roboczego ze wstążką.
- Wtyczka nie jest podpisana cyfrowo — przy `SECURELOAD` 1 lub 2 trzeba dodać zaufaną ścieżkę.
- AutoCAD 2024 dostaje zestaw `net48` z katalogu `Contents\2024`. AutoCAD 2025 i 2026 dostają zestaw `net8.0` z `Contents\2025`. Pomylenie tych plików przy ręcznym `NETLOAD` kończy się błędem wczytania.
- Sieć liczona jest jako drzewo od wentylatora. Oczko jest zgłaszane i pomijane. Elementy ze starych poleceń `KANAL` bez zapisanych przyłączy nie wchodzą do `OBLICZ`, dopóki nie narysuje się ich przez `WSTAW`, `SR` lub `PR`.
- Zeta i spadek filtra/nagrzewnicy to wartości orientacyjne powietrza 20°C (ρ = 1,2 kg/m³, ν = 1,51·10⁻⁵ m²/s, chropowatość blachy 0,15 mm), nie wykres producenta.
- Widok przekroju jest symbolem 2D. Dopasowanie kanału działa dla odcinka prostego z dwoma przyłączami.
- Prawy przycisk w trakcie ścieżki w AutoCAD często kończy polecenie. Zmiana rozmiaru w trakcie jest pod słowem `Zmien`.

## Układ repozytorium

```text
src/Wentylacja.Core      geometria, wymiary, prędkość, zestawienie, CSV
src/Wentylacja.Plugin    polecenia AutoCAD, paleta, wstążka, XData, paczka .bundle
tests/Wentylacja.Core.Tests
.github/workflows/build.yml
```
