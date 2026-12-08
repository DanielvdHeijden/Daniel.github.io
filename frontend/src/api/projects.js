import { apiFetch } from "./client.js";

// Alle API-aanroepen voor projecten (/api/projects).

export function getProjects(signal) {
  return apiFetch("/projects", { signal });
}

export function getProject(id, signal) {
  return apiFetch(`/projects/${id}`, { signal });
}

// POST geeft 201 met het nieuwe project (inclusief id).
export function createProject(project) {
  return apiFetch("/projects", { method: "POST", body: project });
}

// PUT en DELETE geven 204 zonder body.
export function updateProject(id, project) {
  return apiFetch(`/projects/${id}`, { method: "PUT", body: project });
}

export function deleteProject(id) {
  return apiFetch(`/projects/${id}`, { method: "DELETE" });
}
