import { Link } from "react-router";
import { formatDatum } from "../utils/datum.js";

// Eén project in het overzicht. Ontvangt het project via de prop project.
export default function ProjectCard({ project }) {
  return (
    <article className="project-card">
      <p className="project-card__details">
        {project.categorie} · <time dateTime={project.datum}>{formatDatum(project.datum)}</time>
      </p>
      <h3>{project.titel}</h3>
      <p className="kaart-samenvatting">{project.beschrijving}</p>
      <Link to={`/projecten/${project.id}`}>
        Bekijk project<span className="visually-hidden">: {project.titel}</span>
      </Link>
    </article>
  );
}
