import { foutUitleg } from "../utils/foutUitleg.js";
import Melding from "./Melding.jsx";

// Toont de schermtoestand van een useApiData-verzoek.
// Geeft null terug bij "success", zodat de pagina zelf de gegevens toont.
export default function LaadStatus({ status, fout, opnieuw, teksten = {} }) {
  if (status === "loading") {
    return <Melding type="info">{teksten.loading ?? "Gegevens laden…"}</Melding>;
  }

  if (status === "empty") {
    return <Melding type="info">{teksten.empty ?? "Er is nog niets om te tonen."}</Melding>;
  }

  if (status === "notfound") {
    return <Melding type="fout">{teksten.notfound ?? "Dit item bestaat niet."}</Melding>;
  }

  if (status === "error") {
    return (
      <div className="laadfout">
        <Melding type="fout">Ophalen mislukt. {foutUitleg(fout)}</Melding>
        {opnieuw && (
          <button type="button" className="btn-primary" onClick={opnieuw}>
            Opnieuw proberen
          </button>
        )}
      </div>
    );
  }

  return null;
}
