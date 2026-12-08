import { apiFetch } from "./client.js";

// Alle API-aanroepen voor blogposts (/api/blogposts).

export function getBlogposts(signal) {
  return apiFetch("/blogposts", { signal });
}

export function getBlogpost(id, signal) {
  return apiFetch(`/blogposts/${id}`, { signal });
}

export function createBlogpost(blogpost) {
  return apiFetch("/blogposts", { method: "POST", body: blogpost });
}

export function updateBlogpost(id, blogpost) {
  return apiFetch(`/blogposts/${id}`, { method: "PUT", body: blogpost });
}

export function deleteBlogpost(id) {
  return apiFetch(`/blogposts/${id}`, { method: "DELETE" });
}
