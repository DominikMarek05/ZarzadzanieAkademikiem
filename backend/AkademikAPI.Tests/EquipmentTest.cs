using AkademikAPI.Models;

namespace AkademikAPI.Tests;
public class EquipmentTest{
	
	[Fact]
	public void sprawdzListeNowegoObiektu(){
		Equipment wyposazenie = new Equipment();
		List<EquipmentReservation> rezerwacje = wyposazenie.Reservations;
		Assert.NotNull(rezerwacje); // Sprawdzenie czy utworzyło pole rezerwacje
		Assert.Empty(rezerwacje); // Sprawdzenie czy lista nic nie przechowuje
	}

	[Theory]
	[InlineData(10, 11, true)]
	[InlineData(12, 11, false)]
	[InlineData(10, 10, false)]
	public void sprawdzPoprawnoscPrzedzialowCzasowych(int godzinaPoczatku, int godzinaKonca, bool czyPoprawny){
		EquipmentReservation rezerwacja = new EquipmentReservation{ StartTime = TimeSpan.FromHours(godzinaPoczatku), EndTime= TimeSpan.FromHours(godzinaKonca) };
		bool wynik = rezerwacja.czyPoprawnyPrzedzialCzasowy();
		Assert.Equal(czyPoprawny, wynik);
	}
}