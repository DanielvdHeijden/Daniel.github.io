import { getGame } from "../api/wikipedia.js";
import { useApiData } from "../hooks/useApiData.js";
import LaadStatus from "./LaadStatus.jsx";

const GAMES = [
  { titel: "Rocket League", pagina: "Rocket League" },
  { titel: "Valorant", pagina: "Valorant" },
  { titel: "FC 26", pagina: "EA Sports FC 26" },
];

function GameCard({ titel, pagina }) {
  return (
    <article className="game-card">
      <div className={`game-card__visual${titel === "Valorant" ? " game-card__visual--logo" : ""}`}>
        {pagina.thumbnail ? <img src={pagina.thumbnail.source} alt={titel} loading="lazy" /> : titel}
      </div>
      <div className="game-card__content">
        <h3>{titel}</h3>
        <p lang={pagina.taal}>{pagina.extract || "Er is nog geen beschrijving beschikbaar."}</p>
        <a href={`https://${pagina.taal}.wikipedia.org/wiki/${encodeURIComponent(pagina.title.replaceAll(" ", "_"))}`}>
          Lees meer op Wikipedia ↗
        </a>
      </div>
    </article>
  );
}

export default function GamesSection() {
  const { data: paginas, status, fout, opnieuw } = useApiData(
    (signal) => Promise.all(GAMES.map((g) => getGame(g.pagina, signal))),
    [],
  );

  return (
    <section className="games-section" aria-labelledby="games-titel">
      <div className="container">
        <p className="games-section__eyebrow">Naast het programmeren</p>
        <h2 id="games-titel">Even een andere uitdaging.</h2>
        <p className="games-section__intro">
          Als ik niet aan het bouwen ben, speel ik graag een potje. Dit zijn drie games die ik graag speel.
        </p>

        <LaadStatus status={status} fout={fout} opnieuw={opnieuw} teksten={{ loading: "Games laden…" }} />

        {status === "success" && (
          <div className="games-grid">
            {GAMES.map((game, i) => (
              <GameCard key={game.titel} titel={game.titel} pagina={paginas[i]} />
            ))}
          </div>
        )}

        <p className="games-section__source">
          Beschrijvingen via Wikipedia, onder <a href="https://creativecommons.org/licenses/by-sa/4.0/">CC BY-SA 4.0</a>.
        </p>
      </div>
    </section>
  );
}
