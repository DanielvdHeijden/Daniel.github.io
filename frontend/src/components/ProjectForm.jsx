import { useRef, useState } from "react";
import { useAuth } from "../auth/useAuth.js";
import { naarInvoerDatum, vandaag } from "../utils/datum.js";
import { foutUitleg, isRechtenFout } from "../utils/foutUitleg.js";
import FormVeld from "./FormVeld.jsx";
import Melding from "./Melding.jsx";

// Zelfde regels als ProjectCreateDto in de API. De API controleert ze daarna nog een keer
// (en controleert ook of de GitHub-URL geldig is).
function controleer(w) {
  const fouten = {};
  if (!w.titel.trim()) fouten.titel = "Titel is verplicht.";
  else if (w.titel.length > 200) fouten.titel = "Titel mag maximaal 200 tekens zijn.";
  if (!w.beschrijving.trim()) fouten.beschrijving = "Beschrijving is verplicht.";
  if (!w.categorie.trim()) fouten.categorie = "Categorie is verplicht.";
  else if (w.categorie.length > 100) fouten.categorie = "Categorie mag maximaal 100 tekens zijn.";
  if (!w.datum) fouten.datum = "Datum is verplicht.";
  return fouten;
}

// Formulier voor toevoegen én wijzigen.
// Props: project (beginwaarden, leeg bij nieuw), knoptekst en onOpslaan(waarden).
export default function ProjectForm({ project, knoptekst, onOpslaan }) {
  const { vernieuw } = useAuth();
  const [waarden, setWaarden] = useState({
    titel: project?.titel ?? "",
    beschrijving: project?.beschrijving ?? "",
    categorie: project?.categorie ?? "",
    gitHubUrl: project?.gitHubUrl ?? "",
    datum: naarInvoerDatum(project?.datum) || vandaag(),
  });
  const [fouten, setFouten] = useState({});
  const [melding, setMelding] = useState(null);
  const [bezig, setBezig] = useState(false);
  const formRef = useRef(null);

  function wijzig(event) {
    const { name, value } = event.target;
    setWaarden((oud) => ({ ...oud, [name]: value }));
  }

  // Focus naar het eerste veld met een fout, zodat toetsenbordgebruikers er direct zijn.
  function focusEersteFout(foutvelden) {
    const eerste = Object.keys(foutvelden)[0];
    formRef.current?.querySelector(`[name="${eerste}"]`)?.focus();
  }

  async function handleSubmit(event) {
    event.preventDefault();
    setMelding(null);

    const nieuweFouten = controleer(waarden);
    setFouten(nieuweFouten);
    if (Object.keys(nieuweFouten).length > 0) {
      setMelding("Controleer de gemarkeerde velden.");
      focusEersteFout(nieuweFouten);
      return;
    }

    setBezig(true);
    try {
      await onOpslaan({
        titel: waarden.titel.trim(),
        beschrijving: waarden.beschrijving.trim(),
        categorie: waarden.categorie.trim(),
        gitHubUrl: waarden.gitHubUrl.trim() || null,
        datum: waarden.datum,
      });
    } catch (error) {
      setFouten(error.fieldErrors ?? {});
      setMelding(foutUitleg(error));
      if (error.fieldErrors) focusEersteFout(error.fieldErrors);
      if (isRechtenFout(error)) vernieuw();
      setBezig(false);
    }
  }

  return (
    <form ref={formRef} className="contact-form beheer-form" onSubmit={handleSubmit} noValidate>
      <FormVeld id="titel" label="Titel" verplicht value={waarden.titel} onChange={wijzig} fout={fouten.titel} maxLength={200} />
      <FormVeld
        id="categorie"
        label="Categorie"
        verplicht
        hint="Bijvoorbeeld School, Werk of Zelfgemaakt."
        value={waarden.categorie}
        onChange={wijzig}
        fout={fouten.categorie}
        maxLength={100}
      />
      <FormVeld
        id="beschrijving"
        label="Beschrijving"
        verplicht
        als="textarea"
        rows={6}
        value={waarden.beschrijving}
        onChange={wijzig}
        fout={fouten.beschrijving}
      />
      <FormVeld
        id="gitHubUrl"
        label="GitHub-URL"
        hint="Optioneel, bijvoorbeeld https://github.com/gebruiker/project."
        type="url"
        value={waarden.gitHubUrl}
        onChange={wijzig}
        fout={fouten.gitHubUrl}
      />
      <FormVeld id="datum" label="Datum" verplicht type="date" value={waarden.datum} onChange={wijzig} fout={fouten.datum} />

      {fouten.algemeen && <p className="field-error">{fouten.algemeen}</p>}

      <button className="btn-primary" type="submit" disabled={bezig}>
        {bezig ? "Opslaan…" : knoptekst}
      </button>

      <Melding type="fout">{melding}</Melding>
    </form>
  );
}
