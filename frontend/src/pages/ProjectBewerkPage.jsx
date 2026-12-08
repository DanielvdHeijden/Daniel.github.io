import { Link, useNavigate, useParams } from "react-router";
import { getProject, updateProject } from "../api/projects.js";
import AlleenVoorSchrijvers from "../components/AlleenVoorSchrijvers.jsx";
import LaadStatus from "../components/LaadStatus.jsx";
import ProjectForm from "../components/ProjectForm.jsx";
import { useApiData } from "../hooks/useApiData.js";

export default function ProjectBewerkPage() {
  const { projectId } = useParams();
  const { data: project, status, fout, opnieuw } = useApiData((signal) => getProject(projectId, signal), [projectId]);
  const navigate = useNavigate();

  async function opslaan(waarden) {
    // PUT /api/projects/{id} -> 204 No Content.
    await updateProject(projectId, waarden);
    navigate(`/projecten/${projectId}`, { state: { melding: "Wijzigingen opgeslagen in de database." } });
  }

  return (
    <section className="pagina" aria-labelledby="form-titel">
      <div className="container form-pagina">
        <Link className="terug-link" to={`/projecten/${projectId}`}>
          ← Terug naar het project
        </Link>
        <div className="contact-card">
          <p className="contact-card__eyebrow">Beheer</p>
          <h1 id="form-titel">Project bewerken</h1>
          <AlleenVoorSchrijvers>
            <LaadStatus
              status={status}
              fout={fout}
              opnieuw={opnieuw}
              teksten={{ loading: "Project laden…", notfound: `Er bestaat geen project met id "${projectId}".` }}
            />
            {status === "success" && (
              // key: bij een ander project begint het formulier opnieuw met de juiste waarden.
              <ProjectForm key={project.id} project={project} knoptekst="Wijzigingen opslaan" onOpslaan={opslaan} />
            )}
          </AlleenVoorSchrijvers>
        </div>
      </div>
    </section>
  );
}
