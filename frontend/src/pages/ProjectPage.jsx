import { useState } from "react";
import { Link, useNavigate, useParams } from "react-router";
import { deleteProject, getProject } from "../api/projects.js";
import { useAuth } from "../auth/useAuth.js";
import LaadStatus from "../components/LaadStatus.jsx";
import Melding from "../components/Melding.jsx";
import VerwijderKnop from "../components/VerwijderKnop.jsx";
import { useApiData } from "../hooks/useApiData.js";
import { useFlashMelding } from "../hooks/useFlashMelding.js";
import { formatDatum } from "../utils/datum.js";
import { foutUitleg, isRechtenFout } from "../utils/foutUitleg.js";

export default function ProjectPage() {
  // useParams leest het id uit de URL /projecten/:projectId.
  // Verandert het id, dan haalt useApiData het nieuwe project op en breekt het oude verzoek af.
  const { projectId } = useParams();
  const { data: project, status, fout, opnieuw } = useApiData((signal) => getProject(projectId, signal), [projectId]);
  const { magSchrijven, vernieuw } = useAuth();
  const navigate = useNavigate();
  const flash = useFlashMelding();
  const [actieFout, setActieFout] = useState(null);

  async function verwijder() {
    setActieFout(null);
    try {
      await deleteProject(project.id);
      navigate("/projecten", { state: { melding: `Project "${project.titel}" is verwijderd.` } });
    } catch (error) {
      setActieFout(foutUitleg(error));
      if (isRechtenFout(error)) vernieuw();
    }
  }

  return (
    <section className="pagina" aria-labelledby="detail-titel">
      <div className="container detail">
        <Link className="terug-link" to="/projecten">
          ← Alle projecten
        </Link>

        <Melding type="succes">{flash}</Melding>
        <LaadStatus
          status={status}
          fout={fout}
          opnieuw={opnieuw}
          teksten={{
            loading: "Project laden…",
            notfound: `Er bestaat geen project met id "${projectId}". Misschien is het verwijderd.`,
          }}
        />

        {status === "success" && (
          <article>
            <p className="pagina__eyebrow">
              {project.categorie} · <time dateTime={project.datum}>{formatDatum(project.datum)}</time>
            </p>
            <h1 id="detail-titel">{project.titel}</h1>
            <p className="detail__tekst">{project.beschrijving}</p>

            {project.gitHubUrl && (
              <p>
                <a className="btn-primary" href={project.gitHubUrl} target="_blank" rel="noopener noreferrer">
                  Bekijk op GitHub <span aria-hidden="true">↗</span>
                </a>
              </p>
            )}

            {magSchrijven && (
              <div className="beheer-acties" aria-label="Beheer">
                <Link className="btn-primary btn-lime" to={`/projecten/${project.id}/bewerken`}>
                  Bewerken
                </Link>
                <VerwijderKnop naam={project.titel} onBevestig={verwijder} />
              </div>
            )}
            <Melding type="fout">{actieFout}</Melding>
          </article>
        )}
      </div>
    </section>
  );
}
