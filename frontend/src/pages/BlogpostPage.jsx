import { useState } from "react";
import { Link, useNavigate, useParams } from "react-router";
import { deleteBlogpost, getBlogpost } from "../api/blogposts.js";
import { useAuth } from "../auth/useAuth.js";
import LaadStatus from "../components/LaadStatus.jsx";
import Melding from "../components/Melding.jsx";
import VerwijderKnop from "../components/VerwijderKnop.jsx";
import { useApiData } from "../hooks/useApiData.js";
import { useFlashMelding } from "../hooks/useFlashMelding.js";
import { formatDatum } from "../utils/datum.js";
import { foutUitleg, isRechtenFout } from "../utils/foutUitleg.js";

export default function BlogpostPage() {
  const { blogpostId } = useParams();
  const { data: blogpost, status, fout, opnieuw } = useApiData(
    (signal) => getBlogpost(blogpostId, signal),
    [blogpostId],
  );
  const { magSchrijven, vernieuw } = useAuth();
  const navigate = useNavigate();
  const flash = useFlashMelding();
  const [actieFout, setActieFout] = useState(null);

  async function verwijder() {
    setActieFout(null);
    try {
      await deleteBlogpost(blogpost.id);
      navigate("/blog", { state: { melding: `Blogpost "${blogpost.titel}" is verwijderd.` } });
    } catch (error) {
      setActieFout(foutUitleg(error));
      if (isRechtenFout(error)) vernieuw();
    }
  }

  return (
    <section className="pagina" aria-labelledby="detail-titel">
      <div className="container detail">
        <Link className="terug-link" to="/blog">
          ← Alle blogposts
        </Link>

        <Melding type="succes">{flash}</Melding>
        <LaadStatus
          status={status}
          fout={fout}
          opnieuw={opnieuw}
          teksten={{
            loading: "Blogpost laden…",
            notfound: `Er bestaat geen blogpost met id "${blogpostId}". Misschien is hij verwijderd.`,
          }}
        />

        {status === "success" && (
          <article>
            <p className="pagina__eyebrow">
              <time dateTime={blogpost.publicatiedatum}>{formatDatum(blogpost.publicatiedatum)}</time>
            </p>
            <h1 id="detail-titel">{blogpost.titel}</h1>
            {/* Een lege regel in de inhoud wordt een nieuwe alinea. */}
            {blogpost.inhoud.split(/\n\s*\n/).map((alinea, i) => (
              <p key={i} className="detail__tekst">
                {alinea}
              </p>
            ))}

            {magSchrijven && (
              <div className="beheer-acties" aria-label="Beheer">
                <Link className="btn-primary btn-lime" to={`/blog/${blogpost.id}/bewerken`}>
                  Bewerken
                </Link>
                <VerwijderKnop naam={blogpost.titel} onBevestig={verwijder} />
              </div>
            )}
            <Melding type="fout">{actieFout}</Melding>
          </article>
        )}
      </div>
    </section>
  );
}
