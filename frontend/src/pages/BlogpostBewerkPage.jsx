import { Link, useNavigate, useParams } from "react-router";
import { getBlogpost, updateBlogpost } from "../api/blogposts.js";
import AlleenVoorSchrijvers from "../components/AlleenVoorSchrijvers.jsx";
import BlogpostForm from "../components/BlogpostForm.jsx";
import LaadStatus from "../components/LaadStatus.jsx";
import { useApiData } from "../hooks/useApiData.js";

export default function BlogpostBewerkPage() {
  const { blogpostId } = useParams();
  const { data: blogpost, status, fout, opnieuw } = useApiData(
    (signal) => getBlogpost(blogpostId, signal),
    [blogpostId],
  );
  const navigate = useNavigate();

  async function opslaan(waarden) {
    await updateBlogpost(blogpostId, waarden);
    navigate(`/blog/${blogpostId}`, { state: { melding: "Wijzigingen opgeslagen in de database." } });
  }

  return (
    <section className="pagina" aria-labelledby="form-titel">
      <div className="container form-pagina">
        <Link className="terug-link" to={`/blog/${blogpostId}`}>
          ← Terug naar de blogpost
        </Link>
        <div className="contact-card">
          <p className="contact-card__eyebrow">Beheer</p>
          <h1 id="form-titel">Blogpost bewerken</h1>
          <AlleenVoorSchrijvers>
            <LaadStatus
              status={status}
              fout={fout}
              opnieuw={opnieuw}
              teksten={{ loading: "Blogpost laden…", notfound: `Er bestaat geen blogpost met id "${blogpostId}".` }}
            />
            {status === "success" && (
              <BlogpostForm key={blogpost.id} blogpost={blogpost} knoptekst="Wijzigingen opslaan" onOpslaan={opslaan} />
            )}
          </AlleenVoorSchrijvers>
        </div>
      </div>
    </section>
  );
}
