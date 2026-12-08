using System;
using System.Collections.Generic;
using System.Text;
using AkademikAPI.Models;

namespace AkademikAPI.Tests;

public class StudentTest
{

	[Fact]
	public void sprawdzenieBrakuRoomIDNowegoStudenta(){
		Student student = new Student();
		int? idPokoju = student.RoomId;
		Assert.Null(idPokoju);
	}

	[Theory]
	[InlineData(1, true)]
	[InlineData(0, false)]
	[InlineData(6, false)]
	[InlineData(5, true)]
	[InlineData(-1, false)]
	public void sprawdzeniePoprawnosciRokuStudiow(int rokStudiow, bool zwracanaWartosc){
		Student student = new Student{ YearOfStudy = rokStudiow};
		bool wynik = student.czyPoprawnyRokStudiow();
		Assert.Equal(zwracanaWartosc, wynik);
	}
}
