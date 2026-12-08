using AkademikAPI.Models;
namespace AkademikAPI.Tests;

public class PokojTest
{
    [Fact]
    public void DomyslnaPojemnoscPokoju()
    {
        Pokoj pokoj = new Pokoj(); // Arrange (Przygotuj)
        int pojemnosc = pokoj.Capacity; // Act (Wykonaj)
		Assert.Equal(2, pojemnosc); // Assert (Sprawdź) 
    }

    [Fact]
    public void sprawdzenieDomyslnegoPrefiksu(){
        Pokoj pokoj = new Pokoj();
        RoomPrefix prefiks = pokoj.RoomPrefix;
        Assert.Equal(RoomPrefix.A, prefiks);
        Assert.IsType<RoomPrefix>(prefiks);
    }

    [Theory]
    [InlineData(RoomPrefix.A, "A")]
    [InlineData(RoomPrefix.B, "B")]
    public void sprawdzeniePoprawnosciPrefiksowZBaza(RoomPrefix prefiks, string nazwa){
        Pokoj pokoj = new Pokoj { RoomPrefix = prefiks };
        String zczytanyPrefiks = pokoj.RoomPrefix.ToString();
        Assert.Equal(prefiks, pokoj.RoomPrefix);
        Assert.Equal(nazwa, zczytanyPrefiks);
    }
}
