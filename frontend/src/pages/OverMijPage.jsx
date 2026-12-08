import GamesSection from "../components/GamesSection.jsx";

// De "Who Am I"-pagina (was blog.html in de oude versie van de site).
const ERVARING = [
  {
    label: "Shopmonkey · Werkervaring",
    titel: "Front-end developer",
    tekst:
      "Webshops ontwikkelen en verbeteren met Shopify en Lightspeed. Van navigatie en productpagina’s tot maatwerk in de winkelervaring.",
  },
  {
    label: "De Haagse Hogeschool · HBO-ICT",
    titel: "Software Engineering",
    tekst: "Mijn technische basis verbreden en leren hoe je software ontwerpt die ook achter de schermen goed in elkaar zit.",
  },
  {
    label: "Opleiding",
    titel: "MBO-4 afgerond",
    tekst: "Een praktische basis waarop ik verder bouw in mijn werk en hbo-opleiding.",
  },
];

const GEREEDSCHAP = [
  { groep: "Front-end", regels: ["HTML · CSS / SCSS · JavaScript", "React · Next.js"] },
  { groep: "E-commerce", regels: ["Shopify / Liquid", "Lightspeed / Twig"] },
  { groep: "Back-end & tools", regels: [".NET / C# · SQL", "Git · GitHub"] },
];

function ErvaringItem({ label, titel, tekst }) {
  return (
    <article className="experience-item">
      <p className="experience-item__label">{label}</p>
      <h3>{titel}</h3>
      <p className="experience-item__description">{tekst}</p>
    </article>
  );
}

export default function OverMijPage() {
  return (
    <>
      <section className="portfolio-about" aria-labelledby="about-title">
        <div className="portfolio-about__inner container">
          <p className="portfolio-about__eyebrow">Over mij</p>
          <div className="portfolio-about__grid">
            <div className="portfolio-about__content">
              <h1 id="about-title">
                Nieuwsgierig van
                <br />
                nature.
                <br />
                Developer in de
                <br />
                praktijk.
              </h1>
              <h2>Hoi, ik ben Daniel.</h2>
              <p>
                Ik studeer HBO-ICT Software Engineering aan De Haagse Hogeschool. Daarnaast werk ik als front-end
                developer bij Shopmonkey, waar ik aan webshops bouw met Shopify en Lightspeed.
              </p>
              <p>
                Wat ik leuk vind? Een idee vertalen naar iets dat mensen echt kunnen gebruiken. Van een soepel werkend
                menu tot een complete gebruikerservaring: ik zoek graag uit hoe het beter kan.
              </p>
            </div>

            <aside className="about-profile" aria-labelledby="profile-name">
              <p className="about-profile__label">Even voorstellen</p>
              <div className="about-profile__initials">
                <img src="/img/portret.jpeg" alt="Portret van Daniel van der Heijden" className="about-profile__image" />
              </div>
              <h2 id="profile-name">
                Daniel
                <br />
                van der Heijden
              </h2>
              <p className="about-profile__roles">Developer · Student · Maker</p>
              <p className="about-profile__description">
                Naast mijn werk en studie vind je me in de sportschool, achter een game of op reis.
              </p>
            </aside>
          </div>
        </div>
      </section>

      <section className="portfolio-background" aria-labelledby="background-title">
        <div className="container">
          <p className="portfolio-background__eyebrow">02 / Mijn achtergrond</p>
          <div className="portfolio-background__grid">
            <div className="portfolio-background__content">
              <h2 id="background-title">Leren door te bouwen.</h2>
              <div className="portfolio-background__experience">
                {ERVARING.map((item) => (
                  <ErvaringItem key={item.titel} {...item} />
                ))}
              </div>
            </div>

            <aside className="portfolio-toolkit" aria-labelledby="toolkit-title">
              <h2 id="toolkit-title">Mijn gereedschapskist</h2>
              {GEREEDSCHAP.map(({ groep, regels }) => (
                <div key={groep} className="portfolio-toolkit__group">
                  <h3>{groep}</h3>
                  <p>
                    {regels[0]}
                    <br />
                    {regels[1]}
                  </p>
                </div>
              ))}
            </aside>
          </div>
        </div>
      </section>

      <GamesSection />
    </>
  );
}
