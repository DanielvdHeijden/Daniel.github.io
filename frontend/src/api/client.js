// Gedeelde API-client: alle componenten praten via deze functie met de API.
// - De basis-URL is relatief (/api/...). Lokaal stuurt de Vite-proxy dit door.
// - credentials: "include" zorgt dat de Identity-cookie meegaat.
// - Bij POST/PUT/DELETE haalt de client eerst een CSRF-token op en stuurt dat mee in X-CSRF-TOKEN.
// - Een foutantwoord wordt een ApiError met status en (bij 400) fouten per veld.

export class ApiError extends Error {
  constructor(status, message, fieldErrors = {}) {
    super(message);
    this.name = "ApiError";
    this.status = status; // 0 = de API was niet bereikbaar
    this.fieldErrors = fieldErrors; // { titel: "Titel is verplicht." }
  }
}

// "Titel" of "$.titel" uit ProblemDetails wordt "titel", zodat het past bij de formuliervelden.
function veldnaam(key) {
  const naam = key.replace(/^\$\.?/, "").split(".").pop() ?? "";
  return naam.charAt(0).toLowerCase() + naam.slice(1);
}

async function maakFout(response) {
  let problem = null;
  try {
    problem = await response.json();
  } catch {
    // Geen JSON in het antwoord (bijv. een lege 401): dan alleen de status.
  }

  const fieldErrors = {};
  if (problem?.errors) {
    for (const [key, berichten] of Object.entries(problem.errors)) {
      const naam = veldnaam(key) || "algemeen";
      fieldErrors[naam] = Array.isArray(berichten) ? berichten.join(" ") : String(berichten);
    }
  }

  const bericht = problem?.detail || problem?.title || `Verzoek mislukt (status ${response.status}).`;
  return new ApiError(response.status, bericht, fieldErrors);
}

// Het token hoort bij de ingelogde gebruiker, dus we halen het vlak voor elke schrijfactie op
// (na inloggen of uitloggen is een oud token niet meer geldig).
async function haalCsrfToken(signal) {
  const response = await fetch("/api/security/csrf", { credentials: "include", cache: "no-store", signal });
  if (!response.ok) throw await maakFout(response);
  const { token } = await response.json();
  return token;
}

export async function apiFetch(pad, { method = "GET", body, signal } = {}) {
  const headers = {};
  if (body !== undefined) headers["Content-Type"] = "application/json";

  let response;
  try {
    if (method !== "GET") headers["X-CSRF-TOKEN"] = await haalCsrfToken(signal);

    response = await fetch(`/api${pad}`, {
      method,
      signal,
      credentials: "include",
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined,
    });
  } catch (error) {
    if (error.name === "AbortError" || error instanceof ApiError) throw error;
    throw new ApiError(0, "De API is niet bereikbaar. Probeer het later opnieuw.");
  }

  if (!response.ok) throw await maakFout(response);

  // 204 No Content (PUT, DELETE, logout) heeft geen body.
  if (response.status === 204) return null;
  const tekst = await response.text();
  return tekst ? JSON.parse(tekst) : null;
}
