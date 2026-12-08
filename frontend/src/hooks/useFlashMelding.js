import { useEffect, useState } from "react";
import { useLocation, useNavigate } from "react-router";

// Leest een melding die met navigate(pad, { state: { melding } }) is meegegeven
// (bijv. "Project opgeslagen.") en haalt die daarna uit de browsergeschiedenis,
// zodat hij na verversen niet opnieuw verschijnt.
export function useFlashMelding() {
  const location = useLocation();
  const navigate = useNavigate();
  const [melding, setMelding] = useState(location.state?.melding ?? null);
  const [vorigeKey, setVorigeKey] = useState(location.key);

  // Nieuwe navigatie binnen dezelfde pagina: melding bijwerken.
  // Na ons eigen "opruimen" (state.gewist) blijft de melding staan.
  if (location.key !== vorigeKey) {
    setVorigeKey(location.key);
    if (!location.state?.gewist) setMelding(location.state?.melding ?? null);
  }

  useEffect(() => {
    if (location.state?.melding) {
      navigate(location.pathname, { replace: true, state: { gewist: true } });
    }
  }, [location, navigate]);

  return melding;
}
