Feature: Student rezerwujacy zasoby wspolne

Scenario: Mieszkaniec akademika chce zarezerwowac obiekt sportowy, pralke, suszarke, lub swietlice bez dzwonienia do recepcji
	 Given Student z numerem indeksu "123123" posiadajacy aktywny status mieszkanca akademika jest zalogowany.
	 When Przechodzi do rezerwacji pralek i rezerwuje dostepny termin dla wybranego urzadzenia.
	 Then Termin zostaje zablokowany, a obiekt zostaje przypisany do mieszkanca.