import { useRef, useState } from "react";
import { useAuth } from "../auth/useAuth.js";
import { naarInvoerDatum, vandaag } from "../utils/datum.js";
import { foutUitleg, isRechtenFout } from "../utils/foutUitleg.js";
import FormVeld from "./FormVeld.jsx";
import Melding from "./Melding.jsx";

// Zelfde regels als BlogpostCreateDto in de API; de API controleert ze nog een keer.
function controleer(w) {
  const fouten = {};
  if (!w.titel.trim()) fouten.titel = "Titel is verplicht.";
  else if (w.titel.length > 200) fouten.titel = "Titel mag maximaal 200 tekens zijn.";
  if (!w.inhoud.trim()) fouten.inhoud = "Inhoud is verplicht.";
  if (!w.publicatiedatum) fouten.publicatiedatum = "Publicatiedatum is verplicht.";
  return fouten;
}

// Formulier voor toevoegen én wijzigen van een blogpost.
export default function BlogpostForm({ blogpost, knoptekst, onOpslaan }) {
  const { vernieuw } = useAuth();
  const [waarden, setWaarden] = useState({
    titel: blogpost?.titel ?? "",
    inhoud: blogpost?.inhoud ?? "",
    publicatiedatum: naarInvoerDatum(blogpost?.publicatiedatum) || vandaag(),
  });
  const [fouten, setFouten] = useState({});
  const [melding, setMelding] = useState(null);
  const [bezig, setBezig] = useState(false);
  const formRef = useRef(null);

  function wijzig(event) {
    const { name, value } = event.target;
    setWaarden((oud) => ({ ...oud, [name]: value }));
  }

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
        inhoud: waarden.inhoud.trim(),
        publicatiedatum: waarden.publicatiedatum,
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
        id="inhoud"
        label="Inhoud"
        verplicht
        als="textarea"
        rows={10}
        hint="Een lege regel begint een nieuwe alinea."
        value={waarden.inhoud}
        onChange={wijzig}
        fout={fouten.inhoud}
      />
      <FormVeld
        id="publicatiedatum"
        label="Publicatiedatum"
        verplicht
        type="date"
        value={waarden.publicatiedatum}
        onChange={wijzig}
        fout={fouten.publicatiedatum}
      />

      {fouten.algemeen && <p className="field-error">{fouten.algemeen}</p>}

      <button className="btn-primary" type="submit" disabled={bezig}>
        {bezig ? "Opslaan…" : knoptekst}
      </button>

      <Melding type="fout">{melding}</Melding>
    </form>
  );
}
