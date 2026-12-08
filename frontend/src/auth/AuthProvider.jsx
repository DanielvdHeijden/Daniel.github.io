import { useCallback, useEffect, useState } from "react";
import * as authApi from "../api/auth.js";
import { AuthContext } from "./AuthContext.js";

// Houdt bij wie er is ingelogd. React bewaart zelf geen wachtwoord of token:
// de API zet een HttpOnly-cookie die JavaScript niet kan lezen.
// Na een paginaverversing vragen we daarom aan de API (GET /api/auth/me) wie de gebruiker is.
export default function AuthProvider({ children }) {
  const [gebruiker, setGebruiker] = useState(null); // { id, email, rollen } of null
  const [status, setStatus] = useState("loading"); // loading | ready

  // Bij het starten van de app (ook na verversen): vraag de API wie er ingelogd is.
  // 401 betekent: niemand.
  useEffect(() => {
    const controller = new AbortController();
    authApi
      .getMe(controller.signal)
      .then(setGebruiker, (error) => {
        if (error.name !== "AbortError") setGebruiker(null);
      })
      .finally(() => {
        if (!controller.signal.aborted) setStatus("ready");
      });
    return () => controller.abort();
  }, []);

  // Opnieuw opvragen, bijv. na inloggen of na een 401/403 van de API.
  const vernieuw = useCallback(async () => {
    try {
      setGebruiker(await authApi.getMe());
    } catch {
      setGebruiker(null);
    }
  }, []);

  async function login(email, password) {
    await authApi.login(email, password);
    await vernieuw();
  }

  async function logout() {
    try {
      await authApi.logout();
    } catch (error) {
      // 401: de cookie was al verlopen, de gebruiker is dus al uitgelogd.
      if (error.status !== 401) throw error;
    } finally {
      setGebruiker(null);
    }
  }

  const rollen = gebruiker?.rollen ?? [];
  const waarde = {
    gebruiker,
    status,
    rollen,
    isIngelogd: gebruiker !== null,
    // Alleen voor de zichtbaarheid van knoppen; de API controleert de rol zelf opnieuw.
    magSchrijven: rollen.includes("Editor") || rollen.includes("Admin"),
    login,
    logout,
    vernieuw,
  };

  return <AuthContext value={waarde}>{children}</AuthContext>;
}
