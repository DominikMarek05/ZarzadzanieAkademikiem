Feature: Ciche zglaszanie usterki

Scenario: Jako mieszkaniec chce zglosic awarie techniczna w pokoju lub przestrzeni wspolnej w pelni cyfrowo, aby usterka zostala naprawiona bez koniecznosci dzwonienia lub chodzenia do administracji
	Given Aktywny mieszkaniec akademika u ktorego pojawila się usterka lub awaria.
	When Zglasza usterke, uzupelnia opis problemu, opcjonalnie zalacza zdjecie.
	Then Zgloszenie trafia do kolejki personelu technicznego, student moze sledzic status naprawy.