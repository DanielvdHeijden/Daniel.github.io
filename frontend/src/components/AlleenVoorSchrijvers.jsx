import { Link, useLocation } from "react-router";
import { useAuth } from "../auth/useAuth.js";
import Melding from "./Melding.jsx";

// Toont de beheerformulieren alleen aan Editor en Admin.
// Dit is alleen voor de duidelijkheid van de interface: de API controleert de rol
// bij iedere schrijfactie zelf en geeft anders 401 of 403.
export default function AlleenVoorSchrijvers({ children }) {
  const { status, isIngelogd, magSchrijven, rollen } = useAuth();
  const location = useLocation();

  if (status === "loading") {
    return <Melding>Aanmeldstatus controleren…</Melding>;
  }

  if (!isIngelogd) {
    return (
      <div className="toegang-geweigerd">
        <Melding type="fout">
          Je bent niet ingelogd. Alleen een Editor of Admin kan inhoud beheren (de API zou hier 401 geven).
        </Melding>
        <Link className="btn-primary" to="/inloggen" state={{ van: location.pathname }}>
          Inloggen
        </Link>
      </div>
    );
  }

  if (!magSchrijven) {
    return (
      <Melding type="fout">
        Je bent ingelogd als {rollen.join(", ") || "gebruiker zonder rol"}. Die rol mag geen inhoud beheren;
        daarvoor is Editor of Admin nodig (de API zou hier 403 geven).
      </Melding>
    );
  }

  return children;
}
