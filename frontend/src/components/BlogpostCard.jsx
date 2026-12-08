import { Link } from "react-router";
import { formatDatum } from "../utils/datum.js";

// Eén blogpost in het overzicht. Ontvangt de blogpost via de prop blogpost.
export default function BlogpostCard({ blogpost }) {
  return (
    <article className="project-card">
      <p className="project-card__details">
        <time dateTime={blogpost.publicatiedatum}>{formatDatum(blogpost.publicatiedatum)}</time>
      </p>
      <h3>{blogpost.titel}</h3>
      <p className="kaart-samenvatting">{blogpost.inhoud}</p>
      <Link to={`/blog/${blogpost.id}`}>
        Lees verder<span className="visually-hidden">: {blogpost.titel}</span>
      </Link>
    </article>
  );
}
