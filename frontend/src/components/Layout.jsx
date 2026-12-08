import { useEffect } from "react";
import { Outlet, useLocation } from "react-router";
import Footer from "./Footer.jsx";
import Header from "./Header.jsx";

// Vaste opbouw van iedere pagina: header, de pagina van de huidige route, footer.
export default function Layout() {
  const { pathname } = useLocation();

  // Bij een nieuwe route bovenaan de pagina beginnen, net als bij een gewone link.
  useEffect(() => {
    window.scrollTo(0, 0);
  }, [pathname]);

  return (
    <>
      <a className="skip-link" href="#inhoud">
        Naar de inhoud
      </a>
      <Header />
      <main id="inhoud" tabIndex={-1}>
        <Outlet />
      </main>
      <Footer />
    </>
  );
}
