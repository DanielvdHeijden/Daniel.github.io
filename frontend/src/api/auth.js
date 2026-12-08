import { apiFetch } from "./client.js";

// Aanmelden via de Identity-routes van de API.
// Het wachtwoord gaat alleen in de body van het verzoek mee en wordt nergens bewaard.

// MapIdentityApi: nieuwe gebruiker. De API geeft die zelf de rol Gast.
export function register(email, password) {
  return apiFetch("/auth/register", { method: "POST", body: { email, password } });
}

// MapIdentityApi: met useCookies=true zet de API een HttpOnly-cookie (portfolio.auth).
export function login(email, password) {
  return apiFetch("/auth/login?useCookies=true", { method: "POST", body: { email, password } });
}

// Eigen route in AuthController: verwijdert de cookie.
export function logout() {
  return apiFetch("/auth/logout", { method: "POST" });
}

// Eigen route in AuthController: wie is er ingelogd en met welke rollen? 401 = niemand.
export function getMe(signal) {
  return apiFetch("/auth/me", { signal });
}
