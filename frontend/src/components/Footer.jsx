import { Link } from "react-router";

export default function Footer() {
  return (
    <footer className="portfolio-footer">
      <div className="portfolio-footer__inner">
        <p className="portfolio-footer__eyebrow">Een idee, vraag of leuke uitdaging?</p>

        <h2>
          Laten we iets
          <br />
          moois bouwen.
        </h2>

        <Link to="/contact" className="portfolio-footer__btn btn-primary btn-lime">
          Stuur me een bericht
        </Link>

        <div className="portfolio-footer__bottom">
          <p>© 2026 Daniel van der Heijden · Gehost op Azure met Docker en GitHub Actions</p>
          <a href="https://github.com/DanielvdHeijden" target="_blank" rel="noopener noreferrer">
            GitHub <span aria-hidden="true">↗</span>
          </a>
        </div>
      </div>
    </footer>
  );
}
