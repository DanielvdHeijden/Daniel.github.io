import { useState } from "react";
import { Link, NavLink, useNavigate } from "react-router";
import { useAuth } from "../auth/useAuth.js";

export default function Header() {
  const { gebruiker, rollen, status, logout } = useAuth();
  const navigate = useNavigate();
  const [bezig, setBezig] = useState(false);

  async function handleLogout() {
    setBezig(true);
    try {
      await logout();
      navigate("/", { state: { melding: "Je bent uitgelogd." } });
    } catch {
      navigate("/", { state: { melding: "Uitloggen bij de API mislukte; ververs de pagina." } });
    } finally {
      setBezig(false);
    }
  }

  return (
    <header className="site-header">
      <div className="container">
        <div className="header-inner">
          <Link to="/" className="logo">
            daniel.
          </Link>

          <nav className="main-nav" aria-label="Hoofdnavigatie">
            <NavLink to="/" end>
              Home
            </NavLink>
            <NavLink to="/projecten">Projecten</NavLink>
            <NavLink to="/blog">Blog</NavLink>
            <NavLink to="/over-mij">Over mij</NavLink>
          </nav>

          <div className="header-account">
            {status === "loading" ? null : gebruiker ? (
              <>
                <Link to="/account" className="header-account__user">
                  {gebruiker.email}
                  <span className="rol-badge">{rollen.join(", ") || "geen rol"}</span>
                </Link>
                <button type="button" className="link-knop" onClick={handleLogout} disabled={bezig}>
                  {bezig ? "Uitloggen…" : "Uitloggen"}
                </button>
              </>
            ) : (
              <NavLink to="/inloggen" className="header-account__login">
                Inloggen
              </NavLink>
            )}
            <Link className="btn-primary contact-btn" to="/contact">
              Contact
            </Link>
          </div>
        </div>
      </div>
    </header>
  );
}
