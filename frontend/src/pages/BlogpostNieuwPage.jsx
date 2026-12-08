import { Link, useNavigate } from "react-router";
import { createBlogpost } from "../api/blogposts.js";
import AlleenVoorSchrijvers from "../components/AlleenVoorSchrijvers.jsx";
import BlogpostForm from "../components/BlogpostForm.jsx";

export default function BlogpostNieuwPage() {
  const navigate = useNavigate();

  async function opslaan(waarden) {
    const nieuw = await createBlogpost(waarden);
    navigate(`/blog/${nieuw.id}`, { state: { melding: "Blogpost toegevoegd en opgeslagen in de database." } });
  }

  return (
    <section className="pagina" aria-labelledby="form-titel">
      <div className="container form-pagina">
        <Link className="terug-link" to="/blog">
          ← Alle blogposts
        </Link>
        <div className="contact-card">
          <p className="contact-card__eyebrow">Beheer</p>
          <h1 id="form-titel">Nieuwe blogpost</h1>
          <AlleenVoorSchrijvers>
            <BlogpostForm knoptekst="Blogpost toevoegen" onOpslaan={opslaan} />
          </AlleenVoorSchrijvers>
        </div>
      </div>
    </section>
  );
}
