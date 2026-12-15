Feature: Wybor pokoju przez przyjetego kandydata

Scenario: Nowo przyjety student z zaakceptowanym wnioskiem chce wybrac konkretny dom studencki i dostepny pokoj, aby mieszkac w warunkach, ktore mu najbardziej odpowiadaja
	Given Student z zaakceptowanym wnioskiem o przydzial miejsca.
	When Wybiera preferowany akademik oraz wolne lozko i pokoj.
	Then Student otrzymuje podsumowanie przydzialu wraz z informacjami kwaterunkowymi.