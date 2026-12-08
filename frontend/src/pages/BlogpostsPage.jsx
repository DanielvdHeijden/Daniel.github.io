import { Link } from "react-router";
import { getBlogposts } from "../api/blogposts.js";
import { useAuth } from "../auth/useAuth.js";
import BlogpostCard from "../components/BlogpostCard.jsx";
import LaadStatus from "../components/LaadStatus.jsx";
import Melding from "../components/Melding.jsx";
import { useApiData } from "../hooks/useApiData.js";
import { useFlashMelding } from "../hooks/useFlashMelding.js";

export default function BlogpostsPage() {
  const { data: blogposts, status, fout, opnieuw } = useApiData((signal) => getBlogposts(signal), []);
  const { magSchrijven } = useAuth();
  const flash = useFlashMelding();

  // Nieuwste blogpost bovenaan.
  const gesorteerd = [...(blogposts ?? [])].sort(
    (a, b) => new Date(b.publicatiedatum) - new Date(a.publicatiedatum),
  );

  return (
    <section className="pagina" aria-labelledby="blog-titel">
      <div className="container">
        <header className="pagina__kop">
          <p className="pagina__eyebrow">Blog</p>
          <h1 id="blog-titel">
            Wat ik maak
            <br />
            en wat ik leer.
          </h1>
          <p className="pagina__intro">
            Korte stukken over mijn projecten, school en werk als front-end developer.
          </p>
          {magSchrijven && (
            <Link className="btn-primary btn-lime" to="/blog/nieuw">
              + Nieuwe blogpost
            </Link>
          )}
        </header>

        <Melding type="succes">{flash}</Melding>
        <LaadStatus
          status={status}
          fout={fout}
          opnieuw={opnieuw}
          teksten={{ loading: "Blogposts laden…", empty: "Er zijn nog geen blogposts." }}
        />

        {status === "success" && (
          <div className="project-grid">
            {gesorteerd.map((blogpost) => (
              <BlogpostCard key={blogpost.id} blogpost={blogpost} />
            ))}
          </div>
        )}
      </div>
    </section>
  );
}
