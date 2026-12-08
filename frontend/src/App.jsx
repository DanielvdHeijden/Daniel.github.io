import { Route, Routes } from "react-router";
import Layout from "./components/Layout.jsx";
import AccountPage from "./pages/AccountPage.jsx";
import BlogpostBewerkPage from "./pages/BlogpostBewerkPage.jsx";
import BlogpostNieuwPage from "./pages/BlogpostNieuwPage.jsx";
import BlogpostPage from "./pages/BlogpostPage.jsx";
import BlogpostsPage from "./pages/BlogpostsPage.jsx";
import ContactPage from "./pages/ContactPage.jsx";
import HomePage from "./pages/HomePage.jsx";
import LoginPage from "./pages/LoginPage.jsx";
import NotFoundPage from "./pages/NotFoundPage.jsx";
import OverMijPage from "./pages/OverMijPage.jsx";
import ProjectBewerkPage from "./pages/ProjectBewerkPage.jsx";
import ProjectNieuwPage from "./pages/ProjectNieuwPage.jsx";
import ProjectPage from "./pages/ProjectPage.jsx";
import ProjectsPage from "./pages/ProjectsPage.jsx";
import RegisterPage from "./pages/RegisterPage.jsx";

// Alle frontendroutes. Let op: /projecten/1 is een React-route;
// de gegevens komen van de API-route /api/projects/1.
export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<HomePage />} />

        <Route path="projecten" element={<ProjectsPage />} />
        <Route path="projecten/nieuw" element={<ProjectNieuwPage />} />
        <Route path="projecten/:projectId" element={<ProjectPage />} />
        <Route path="projecten/:projectId/bewerken" element={<ProjectBewerkPage />} />

        <Route path="blog" element={<BlogpostsPage />} />
        <Route path="blog/nieuw" element={<BlogpostNieuwPage />} />
        <Route path="blog/:blogpostId" element={<BlogpostPage />} />
        <Route path="blog/:blogpostId/bewerken" element={<BlogpostBewerkPage />} />

        <Route path="over-mij" element={<OverMijPage />} />
        <Route path="contact" element={<ContactPage />} />

        <Route path="inloggen" element={<LoginPage />} />
        <Route path="registreren" element={<RegisterPage />} />
        <Route path="account" element={<AccountPage />} />

        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
