import { useState } from "react";
import { Link } from "react-router";
import { getProjects } from "../api/projects.js";
import { useAuth } from "../auth/useAuth.js";
import LaadStatus from "../components/LaadStatus.jsx";
import Melding from "../components/Melding.jsx";
import ProjectCard from "../components/ProjectCard.jsx";
import { useApiData } from "../hooks/useApiData.js";
import { useFlashMelding } from "../hooks/useFlashMelding.js";

export default function ProjectsPage() {
  const { data: projecten, status, fout, opnieuw } = useApiData((signal) => getProjects(signal), []);
  const { magSchrijven } = useAuth();
  const flash = useFlashMelding();

  // Filters in state: de lijst wordt bij iedere wijziging opnieuw berekend.
  const [zoekterm, setZoekterm] = useState("");
  const [categorie, setCategorie] = useState("alle");
  const [sortering, setSortering] = useState("nieuwste");

  const categorieen = [...new Set((projecten ?? []).map((p) => p.categorie))].sort();

  const zichtbaar = (projecten ?? [])
    .filter((p) => categorie === "alle" || p.categorie === categorie)
    .filter((p) => (p.titel + " " + p.beschrijving).toLowerCase().includes(zoekterm.trim().toLowerCase()))
    .sort((a, b) => (sortering === "naam" ? a.titel.localeCompare(b.titel) : new Date(b.datum) - new Date(a.datum)));

  return (
    <section className="pagina" aria-labelledby="projecten-titel">
      <div className="container">
        <header className="pagina__kop">
          <p className="pagina__eyebrow">Mijn projecten</p>
          <h1 id="projecten-titel">
            Van idee naar
            <br />
            een werkende ervaring.
          </h1>
          <p className="pagina__intro">
            Een selectie van mijn werk aan webshops, schoolopdrachten en eigen projecten. Met aandacht voor de
            gebruiker, het ontwerp en de techniek erachter.
          </p>
          {magSchrijven && (
            <Link className="btn-primary btn-lime" to="/projecten/nieuw">
              + Nieuw project
            </Link>
          )}
        </header>

        <Melding type="succes">{flash}</Melding>
        <LaadStatus
          status={status}
          fout={fout}
          opnieuw={opnieuw}
          teksten={{ loading: "Projecten laden…", empty: "Er zijn nog geen projecten." }}
        />

        {status === "success" && (
          <>
            <div className="project-controls filterbalk">
              <div>
                <label htmlFor="project-zoek">Zoeken</label>
                <input
                  id="project-zoek"
                  type="search"
                  value={zoekterm}
                  onChange={(e) => setZoekterm(e.target.value)}
                  placeholder="Zoek op titel of beschrijving"
                />
              </div>
              <div>
                <label htmlFor="project-categorie">Categorie</label>
                <select id="project-categorie" value={categorie} onChange={(e) => setCategorie(e.target.value)}>
                  <option value="alle">Alle projecten</option>
                  {categorieen.map((c) => (
                    <option key={c} value={c}>
                      {c}
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label htmlFor="project-sortering">Sorteren</label>
                <select id="project-sortering" value={sortering} onChange={(e) => setSortering(e.target.value)}>
                  <option value="nieuwste">Nieuwste eerst</option>
                  <option value="naam">Naam A–Z</option>
                </select>
              </div>
            </div>

            <p role="status" className="aantal">
              {zichtbaar.length === 0
                ? "Geen projecten gevonden met deze filters."
                : `${zichtbaar.length} van ${projecten.length} projecten.`}
            </p>

            <div className="project-grid">
              {zichtbaar.map((project) => (
                <ProjectCard key={project.id} project={project} />
              ))}
            </div>
          </>
        )}
      </div>
    </section>
  );
}
