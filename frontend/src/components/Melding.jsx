// Statusmelding voor de uitkomst van een actie.
// type "fout" gebruikt role="alert" (wordt direct voorgelezen), de rest role="status".
export default function Melding({ type = "info", children }) {
  if (!children) return null;
  return (
    <p className={`melding melding--${type}`} role={type === "fout" ? "alert" : "status"}>
      {children}
    </p>
  );
}
