using System;
using System.Collections.Generic;
using System.Text;
using AkademikAPI.Models;

namespace AkademikAPI.Tests;
public class FaultReportTest
{

	[Fact]
	public void sprawdzStatusNowejUsterki(){
		FaultReport usterka = new FaultReport();
		ReportStatus status = usterka.Status;
		Assert.Equal(ReportStatus.Pending, status);
	}

	[Fact]
	public void przyjecieUsterkiBezZdjecia(){
		FaultReport usterka = new FaultReport();
		byte[] obrazek = usterka.Photo;
		String? typPliku = usterka.PhotoContentType;
		Assert.Empty(obrazek);
		Assert.Null(typPliku);
	}

	[Theory]
	[InlineData(ReportStatus.Pending, "Pending")]
	[InlineData(ReportStatus.InProgress, "InProgress")]
	[InlineData(ReportStatus.Rejected, "Rejected")]
	[InlineData(ReportStatus.Resolved, "Resolved")]
	public void sprawdzMozliweStatusy(ReportStatus status, String poprawnaWartosc) {
		FaultReport usterka = new FaultReport { Status = status };
		String stanUsterki = usterka.Status.ToString();
		Assert.Equal(status, usterka.Status);
		Assert.Equal(poprawnaWartosc, stanUsterki);
	}
}
