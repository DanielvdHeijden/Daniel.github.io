import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router";
import App from "./App.jsx";
import AuthProvider from "./auth/AuthProvider.jsx";

// De opmaak van de oude site, plus de stijlen voor de nieuwe React-onderdelen.
import "./styles/style.css";
import "./styles/home.css";
import "./styles/projecten.css";
import "./styles/blog.css";
import "./styles/contact.css";
import "./styles/app.css";

createRoot(document.getElementById("root")).render(
  <StrictMode>
    <BrowserRouter>
      <AuthProvider>
        <App />
      </AuthProvider>
    </BrowserRouter>
  </StrictMode>,
);
