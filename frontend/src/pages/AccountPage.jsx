import { useState } from "react";
import { Link } from "react-router";
import { createProject } from "../api/projects.js";
import { useAuth } from "../auth/useAuth.js";
import Melding from "../components/Melding.jsx";
import { useFlashMelding } from "../hooks/useFlashMelding.js";

// Uitleg per rol.
const ROLUITLEG = {
  Gast: "Je kunt alle projecten en blogposts bekijken, maar niets toevoegen, wijzigen of verwijderen.",
  Editor: "Je kunt projecten en blogposts toevoegen, wijzigen en verwijderen.",
  Admin: "Je kunt projecten en blogposts beheren. Via de API kun je ook gebruikers Editor maken.",
};

export default function AccountPage() {
  const { gebruiker, rollen, status } = useAuth();
  const flash = useFlashMelding();
  const [test, setTest] = useState(null); // { type, tekst }
  const [bezig, setBezig] = useState(false);

  // Stuurt een bewust leeg project naar een beveiligde route (POST /api/projects).
  // De API controleert éérst de aanmelding en de rol, en pas daarna de invoer:
  //   401 = niet ingelogd, 403 = rol mag niet schrijven,
  //   400 = wel toegang, maar het lege project wordt afgekeurd (er wordt niets opgeslagen).
  async function testSchrijfrechten() {
    setBezig(true);
    setTest(null);
    try {
      await createProject({});
      setTest({ type: "succes", tekst: "Onverwacht: het lege project is geaccepteerd." });
    } catch (error) {
      if (error.status === 401) {
        setTest({
          type: "fout",
          tekst: "401 Unauthorized: de API weet niet wie je bent, omdat er geen geldige aanmeldcookie is meegestuurd. Log in om te schrijven.",
        });
      } else if (error.status === 403) {
        setTest({
          type: "fout",
          tekst: "403 Forbidden: de API herkent je wel, maar jouw rol mag geen projecten toevoegen. Daarvoor is Editor of Admin nodig.",
        });
      } else if (error.status === 400) {
        setTest({
          type: "succes",
          tekst: "400 Bad Request: je hebt schrijfrechten. De API liet je door en keurde daarna pas het lege project af, dus er is niets opgeslagen.",
        });
      } else {
        setTest({ type: "fout", tekst: error.message });
      }
    } finally {
      setBezig(false);
    }
  }

  return (
    <section className="pagina" aria-labelledby="account-titel">
      <div className="container detail">
        <p className="pagina__eyebrow">Account</p>
        <h1 id="account-titel">Mijn account</h1>
        <Melding type="succes">{flash}</Melding>

        {status === "loading" ? (
          <Melding>Aanmeldstatus controleren…</Melding>
        ) : gebruiker ? (
          <dl className="gegevens">
            <dt>E-mailadres</dt>
            <dd>{gebruiker.email}</dd>
            <dt>Rol</dt>
            <dd>{rollen.join(", ") || "geen rol"}</dd>
            <dt>Wat mag je?</dt>
            <dd>{rollen.map((r) => ROLUITLEG[r]).filter(Boolean).join(" ") || "Alleen bekijken."}</dd>
          </dl>
        ) : (
          <p>
            Je bent niet ingelogd. <Link to="/inloggen">Log in</Link> of <Link to="/registreren">maak een account</Link>.
          </p>
        )}

        <h2>Schrijfrechten testen</h2>
        <p>
          Deze knop stuurt een leeg project naar de beveiligde route <code>POST /api/projects</code>. Zo zie je wat de API
          antwoordt voor jouw aanmeldstatus en rol. Open de Network-tab van DevTools om het verzoek te bekijken.
        </p>
        <button type="button" className="btn-primary" onClick={testSchrijfrechten} disabled={bezig}>
          {bezig ? "Bezig…" : "Test beveiligde route"}
        </button>
        {test && <Melding type={test.type}>{test.tekst}</Melding>}
      </div>
    </section>
  );
}
