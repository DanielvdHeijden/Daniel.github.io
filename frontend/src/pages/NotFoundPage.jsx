import { Link, useLocation } from "react-router";

// Vangt iedere onbekende React-route af (path="*").
export default function NotFoundPage() {
  const { pathname } = useLocation();

  return (
    <section className="pagina" aria-labelledby="nf-titel">
      <div className="container detail">
        <p className="pagina__eyebrow">404</p>
        <h1 id="nf-titel">Pagina niet gevonden.</h1>
        <p>
          De pagina <code>{pathname}</code> bestaat niet.
        </p>
        <Link className="btn-primary" to="/">
          Naar de homepage
        </Link>
      </div>
    </section>
  );
}
