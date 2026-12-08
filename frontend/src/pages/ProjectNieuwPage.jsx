import { Link, useNavigate } from "react-router";
import { createProject } from "../api/projects.js";
import AlleenVoorSchrijvers from "../components/AlleenVoorSchrijvers.jsx";
import ProjectForm from "../components/ProjectForm.jsx";

export default function ProjectNieuwPage() {
  const navigate = useNavigate();

  async function opslaan(waarden) {
    // POST /api/projects -> 201 met het nieuwe project (inclusief id).
    const nieuw = await createProject(waarden);
    navigate(`/projecten/${nieuw.id}`, { state: { melding: "Project toegevoegd en opgeslagen in de database." } });
  }

  return (
    <section className="pagina" aria-labelledby="form-titel">
      <div className="container form-pagina">
        <Link className="terug-link" to="/projecten">
          ← Alle projecten
        </Link>
        <div className="contact-card">
          <p className="contact-card__eyebrow">Beheer</p>
          <h1 id="form-titel">Nieuw project</h1>
          <AlleenVoorSchrijvers>
            <ProjectForm knoptekst="Project toevoegen" onOpslaan={opslaan} />
          </AlleenVoorSchrijvers>
        </div>
      </div>
    </section>
  );
}
