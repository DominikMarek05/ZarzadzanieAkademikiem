import http from "k6/http";
import { check, sleep } from "k6";

export const options = {
  vus: 50, // 50 użytkowników naraz
  duration: "15s",
  thresholds: {
    http_req_duration: ["p(95)<500"], // 95% zapytań musi odpowiedzieć poniżej 500 ms
    http_req_failed: ["rate<0.01"], // mniej niż 1% błędów
  },
};

export default function () {
  const baseUrl = "http://localhost:5084/api";

  const res1 = http.get(
    `${baseUrl}/equipmentreservations/availability?date=2026-12-16&floor=1`,
  );
  check(res1, {
    "Dostępność rezerwacji obiektów 16 grudnia": (r) => r.status === 200,
  });

  const res2 = http.get(`${baseUrl}/zakwaterowanie/akademiki`);
  check(res2, {
    "Pobranie listy dostępnych akademików": (r) => r.status === 200,
  });

  const res3 = http.get(`${baseUrl}/faultreports/my?studentId=1`);
  check(res3, {
    "Pobranie listy zgłoszeń usterek studenta": (r) => r.status === 200,
  });

  sleep(0.5);
}

// k6 run load-test.js
