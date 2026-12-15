

| Poziom testów | Cel weryfikacji | Narzędzia i biblioteki | Lokalizacja w repozytorium |

| :--- | :--- | :--- | :--- |

| \*\*1. Testy jednostkowe\*\* | Izolowana weryfikacja logiki biznesowej modeli domenowych, walidacji przedziałów czasowych i reguł poprawności danych. | `xUnit` (.NET 10) | `backend/AkademikAPI.Tests/`) |

| \*\*2. Testy komponentowe \*\* | Sprawdzenie współpracy kontrolerów REST API z bazą danych `AkademikDbContext` (zapytania LINQ, kody odpowiedzi HTTP: `200`, `400`, `404` itp.). | `xUnit` + `Microsoft.EntityFrameworkCore.InMemory` | `backend/AkademikAPI.Tests/` |

| \*\*3. Testy wydajnościowe (obciążeniowe)\*\* | Weryfikacja czasu odpowiedzi API oraz stabilności serwera pod jednoczesnym obciążeniem wielu użytkowników. | `Grafana k6` | `performance-tests/load-test.js` |

| \*\*4. Testy akceptacyjne (UAT / BDD)\*\* | Weryfikacja pełnych ścieżek użytkownika (End-to-End) w przeglądarce internetowej na podstawie scenariuszy zapisanych w języku Gherkin (\*Given – When – Then\*). | `Reqnroll` + `Microsoft.Playwright` (Chromium) | `backend/AkademikAPI.UatTests/` (`Features/`, `StepDefinitions/`) |



