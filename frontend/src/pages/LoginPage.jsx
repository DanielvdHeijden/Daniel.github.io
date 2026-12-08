import { useState } from "react";
import { Link, useLocation, useNavigate } from "react-router";
import { useAuth } from "../auth/useAuth.js";
import FormVeld from "../components/FormVeld.jsx";
import Melding from "../components/Melding.jsx";
import { useFlashMelding } from "../hooks/useFlashMelding.js";

export default function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const flash = useFlashMelding();
  const terugNaar = location.state?.van ?? "/account";

  // Het wachtwoord staat alleen tijdelijk in state en gaat alleen naar de API.
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [fouten, setFouten] = useState({});
  const [melding, setMelding] = useState(null);
  const [bezig, setBezig] = useState(false);

  async function handleSubmit(event) {
    event.preventDefault();
    setMelding(null);

    const nieuweFouten = {};
    if (!email.trim()) nieuweFouten.email = "Vul je e-mailadres in.";
    if (!password) nieuweFouten.password = "Vul je wachtwoord in.";
    setFouten(nieuweFouten);
    if (Object.keys(nieuweFouten).length > 0) {
      document.getElementById(Object.keys(nieuweFouten)[0])?.focus();
      return;
    }

    setBezig(true);
    try {
      await login(email.trim(), password);
      navigate(terugNaar, { replace: true, state: { melding: "Je bent ingelogd." } });
    } catch (error) {
      setPassword("");
      setMelding(
        error.status === 401
          ? "Inloggen mislukt (401): e-mailadres of wachtwoord klopt niet."
          : error.message,
      );
      setBezig(false);
    }
  }

  return (
    <section className="pagina" aria-labelledby="login-titel">
      <div className="container form-pagina">
        <div className="contact-card">
          <p className="contact-card__eyebrow">Account</p>
          <h1 id="login-titel">Inloggen</h1>
          <p className="contact-card__description">
            Bezoekers hoeven niet in te loggen. Met een Editor- of Admin-account kun je projecten en blogposts beheren.
          </p>

          <Melding type="succes">{flash}</Melding>

          <form className="contact-form" onSubmit={handleSubmit} noValidate>
            <FormVeld
              id="email"
              label="E-mailadres"
              type="email"
              autoComplete="email"
              verplicht
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              fout={fouten.email}
            />
            <FormVeld
              id="password"
              label="Wachtwoord"
              type="password"
              autoComplete="current-password"
              verplicht
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              fout={fouten.password}
            />
            <button className="btn-primary" type="submit" disabled={bezig}>
              {bezig ? "Inloggen…" : "Inloggen"}
            </button>
            <Melding type="fout">{melding}</Melding>
          </form>

          <p className="contact-card__description">
            Nog geen account? <Link to="/registreren">Registreer je</Link>.
          </p>
        </div>
      </div>
    </section>
  );
}
