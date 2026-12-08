import { useState } from "react";
import FormVeld from "../components/FormVeld.jsx";
import Melding from "../components/Melding.jsx";

// Demoformulier: controleert de invoer, maar verstuurt niets.
export default function ContactPage() {
  const [waarden, setWaarden] = useState({ naam: "", email: "", bericht: "" });
  const [fouten, setFouten] = useState({});
  const [status, setStatus] = useState(null);

  function wijzig(event) {
    const { name, value } = event.target;
    setWaarden((oud) => ({ ...oud, [name]: value }));
  }

  function handleSubmit(event) {
    event.preventDefault();
    const nieuweFouten = {};
    if (!waarden.naam.trim()) nieuweFouten.naam = "Vul je naam in.";
    if (!/^\S+@\S+\.\S+$/.test(waarden.email.trim())) nieuweFouten.email = "Vul een geldig e-mailadres in.";
    if (waarden.bericht.trim().length < 10) nieuweFouten.bericht = "Schrijf een bericht van minimaal 10 tekens.";
    setFouten(nieuweFouten);

    if (Object.keys(nieuweFouten).length > 0) {
      setStatus({ type: "fout", tekst: "Controleer de aangegeven velden." });
      document.getElementById(Object.keys(nieuweFouten)[0])?.focus();
    } else {
      setStatus({ type: "succes", tekst: "Je invoer is geldig! Dit is een demo: er is niets verstuurd." });
    }
  }

  return (
    <section className="contact-page" aria-labelledby="contact-title">
      <div className="container">
        <p className="contact-page__eyebrow">Contact</p>
        <div className="contact-page__grid">
          <div className="contact-card">
            <p className="contact-card__eyebrow">Laten we kennismaken</p>
            <h2>Jouw bericht.</h2>
            <p className="contact-card__description">
              Dit is een demoformulier. Je invoer wordt gecontroleerd, maar er wordt nog geen bericht verstuurd.
            </p>

            <form className="contact-form" onSubmit={handleSubmit} noValidate>
              <FormVeld id="naam" label="Naam" verplicht autoComplete="name" placeholder="Hoe heet je?" value={waarden.naam} onChange={wijzig} fout={fouten.naam} />
              <FormVeld
                id="email"
                label="E-mailadres"
                type="email"
                verplicht
                autoComplete="email"
                placeholder="jij@voorbeeld.nl"
                value={waarden.email}
                onChange={wijzig}
                fout={fouten.email}
              />
              <FormVeld
                id="bericht"
                label="Bericht"
                als="textarea"
                rows={5}
                verplicht
                hint="Schrijf minimaal 10 tekens."
                placeholder="Waar wil je het over hebben?"
                value={waarden.bericht}
                onChange={wijzig}
                fout={fouten.bericht}
              />
              <button className="btn-primary" type="submit">
                Controleer bericht <span aria-hidden="true">↗</span>
              </button>
              {status && <Melding type={status.type}>{status.tekst}</Melding>}
            </form>
          </div>

          <div className="contact-page__content">
            <h1 id="contact-title">
              Een goed idee
              <br />
              begint met
              <br />
              een gesprek.
            </h1>
            <p className="contact-page__intro">
              Een vraag over mijn werk, een interessant project of gewoon even kennismaken? Laat gerust een bericht
              achter.
            </p>
          </div>
        </div>
      </div>
    </section>
  );
}
