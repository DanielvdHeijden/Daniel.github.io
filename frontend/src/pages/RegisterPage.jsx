import { useState } from "react";
import { Link, useNavigate } from "react-router";
import { register } from "../api/auth.js";
import FormVeld from "../components/FormVeld.jsx";
import Melding from "../components/Melding.jsx";

// Identity geeft bij een fout Engelse meldingen met codes als "PasswordTooShort".
// Die vertalen we en koppelen we aan het juiste veld.
const VERTALING = {
  PasswordTooShort: "Het wachtwoord moet minimaal 8 tekens hebben.",
  PasswordRequiresNonAlphanumeric: "Gebruik minimaal één speciaal teken (bijv. ! of #).",
  PasswordRequiresDigit: "Gebruik minimaal één cijfer.",
  PasswordRequiresUpper: "Gebruik minimaal één hoofdletter.",
  PasswordRequiresLower: "Gebruik minimaal één kleine letter.",
  DuplicateUserName: "Er bestaat al een account met dit e-mailadres.",
  DuplicateEmail: "Er bestaat al een account met dit e-mailadres.",
  InvalidEmail: "Dit is geen geldig e-mailadres.",
  InvalidUserName: "Dit is geen geldig e-mailadres.",
};

function koppelIdentityFouten(fieldErrors = {}) {
  const fouten = {};
  for (const [sleutel, origineel] of Object.entries(fieldErrors)) {
    const code = sleutel.charAt(0).toUpperCase() + sleutel.slice(1); // client.js maakte de eerste letter klein
    const bericht = VERTALING[code] ?? origineel;
    const veld = code.startsWith("Password") ? "password" : "email";
    fouten[veld] = fouten[veld] ? `${fouten[veld]} ${bericht}` : bericht;
  }
  return fouten;
}

export default function RegisterPage() {
  const navigate = useNavigate();
  const [waarden, setWaarden] = useState({ email: "", password: "", herhaal: "" });
  const [fouten, setFouten] = useState({});
  const [melding, setMelding] = useState(null);
  const [bezig, setBezig] = useState(false);

  function wijzig(event) {
    const { name, value } = event.target;
    setWaarden((oud) => ({ ...oud, [name]: value }));
  }

  async function handleSubmit(event) {
    event.preventDefault();
    setMelding(null);

    const nieuweFouten = {};
    if (!waarden.email.trim()) nieuweFouten.email = "Vul je e-mailadres in.";
    if (waarden.password.length < 8) nieuweFouten.password = "Het wachtwoord moet minimaal 8 tekens hebben.";
    if (waarden.herhaal !== waarden.password) nieuweFouten.herhaal = "De wachtwoorden zijn niet gelijk.";
    setFouten(nieuweFouten);
    if (Object.keys(nieuweFouten).length > 0) {
      document.getElementById(Object.keys(nieuweFouten)[0])?.focus();
      return;
    }

    setBezig(true);
    try {
      await register(waarden.email.trim(), waarden.password);
      navigate("/inloggen", {
        state: { melding: "Je account is aangemaakt met de rol Gast. Log nu in." },
      });
    } catch (error) {
      if (error.status === 400) {
        setFouten(koppelIdentityFouten(error.fieldErrors));
        setMelding("Registreren mislukt (400). Controleer de gemarkeerde velden.");
      } else {
        setMelding(error.message);
      }
      setBezig(false);
    }
  }

  return (
    <section className="pagina" aria-labelledby="registreer-titel">
      <div className="container form-pagina">
        <div className="contact-card">
          <p className="contact-card__eyebrow">Account</p>
          <h1 id="registreer-titel">Registreren</h1>
          <p className="contact-card__description">
            Een nieuw account krijgt de rol Gast: je kunt alles bekijken, maar niets beheren.
          </p>

          <form className="contact-form" onSubmit={handleSubmit} noValidate>
            <FormVeld
              id="email"
              label="E-mailadres"
              type="email"
              autoComplete="email"
              verplicht
              value={waarden.email}
              onChange={wijzig}
              fout={fouten.email}
            />
            <FormVeld
              id="password"
              label="Wachtwoord"
              type="password"
              autoComplete="new-password"
              verplicht
              hint="Minimaal 8 tekens, met een hoofdletter, een kleine letter, een cijfer en een speciaal teken."
              value={waarden.password}
              onChange={wijzig}
              fout={fouten.password}
            />
            <FormVeld
              id="herhaal"
              label="Herhaal wachtwoord"
              type="password"
              autoComplete="new-password"
              verplicht
              value={waarden.herhaal}
              onChange={wijzig}
              fout={fouten.herhaal}
            />
            <button className="btn-primary" type="submit" disabled={bezig}>
              {bezig ? "Account aanmaken…" : "Account aanmaken"}
            </button>
            <Melding type="fout">{melding}</Melding>
          </form>

          <p className="contact-card__description">
            Heb je al een account? <Link to="/inloggen">Log in</Link>.
          </p>
        </div>
      </div>
    </section>
  );
}
