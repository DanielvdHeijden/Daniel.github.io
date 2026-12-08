import { Link } from "react-router";
import Melding from "../components/Melding.jsx";
import { useFlashMelding } from "../hooks/useFlashMelding.js";

export default function HomePage() {
  const flash = useFlashMelding();

  return (
    <section className="portfolio-hero">
      <div className="portfolio-hero__inner container">
        <div className="portfolio-hero__content">
          <Melding type="succes">{flash}</Melding>
          <p className="portfolio-hero__eyebrow">Front-end developer / HBO-ICT student</p>

          <h1>
            Ik bouw websites
            <br />
            die goed voelen.
            <br />
            En goed werken.
          </h1>

          <p className="portfolio-hero__intro">
            Ik ben Daniel van der Heijden. Ik combineer een scherp oog voor design met praktische
            developmentervaring om het web een beetje beter te maken.
          </p>

          <div className="portfolio-hero__actions">
            <Link to="/projecten" className="btn-primary">
              Bekijk mijn projecten
            </Link>
            <Link to="/over-mij" className="btn-primary btn-lime">
              Meer over mij
            </Link>
          </div>
        </div>

        <aside className="developer-card" aria-label="Mijn aanpak">
          <p className="developer-card__label">Design meets development</p>
          <div className="developer-card__symbol" aria-hidden="true">
            &lt;dv/&gt;
          </div>
          <p className="developer-card__heading">
            Van eerste idee
            <br />
            tot de laatste pixel.
          </p>
          <pre className="developer-card__code">
            <code>{`const daniel = {
  focus: "front-end",
  mindset: "blijven leren",
  detail: true
};`}</code>
          </pre>
        </aside>

        <p className="portfolio-hero__stack">Shopify / Lightspeed / JavaScript / React / .NET</p>
      </div>
    </section>
  );
}
