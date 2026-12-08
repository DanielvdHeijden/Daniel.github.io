import { useEffect, useState } from "react";

// Haalt gegevens op met useEffect en geeft een status terug:
// loading | success | empty | notfound | error.
//
// laad(signal) is een functie uit src/api. Bij een nieuwe waarde in deps (bijv. een ander id)
// wordt het vorige verzoek afgebroken met AbortController. Zo verschijnt altijd het
// laatst gekozen item en nooit een later binnenkomend antwoord van een eerder verzoek.
export function useApiData(laad, deps) {
  const [data, setData] = useState(null);
  const [status, setStatus] = useState("loading");
  const [fout, setFout] = useState(null);
  const [poging, setPoging] = useState(0);

  useEffect(() => {
    const controller = new AbortController();

    async function haalOp() {
      setStatus("loading");
      setFout(null);
      try {
        const resultaat = await laad(controller.signal);
        if (controller.signal.aborted) return;
        setData(resultaat);
        setStatus(Array.isArray(resultaat) && resultaat.length === 0 ? "empty" : "success");
      } catch (error) {
        if (controller.signal.aborted) return;
        setData(null);
        setFout(error);
        setStatus(error.status === 404 ? "notfound" : "error");
      }
    }

    haalOp();
    return () => controller.abort();
    // laad verandert bij iedere render; deps bepalen wanneer we opnieuw ophalen.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [...deps, poging]);

  // Voor een "Opnieuw proberen"-knop.
  const opnieuw = () => setPoging((p) => p + 1);

  return { data, status, fout, opnieuw };
}
