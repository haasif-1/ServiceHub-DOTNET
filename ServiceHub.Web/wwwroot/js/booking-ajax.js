/**
 * Catalog search and booking actions.
 * State-changing calls go through ServiceHubAjax so the anti-forgery token is sent.
 */
document.addEventListener("DOMContentLoaded", () => {
  const searchForm = document.getElementById("service-search-form");
  const results = document.getElementById("service-results");
  if (searchForm && results && window.ServiceHubAjax) {
    searchForm.addEventListener("submit", async (event) => {
      event.preventDefault();
      const button = document.getElementById("service-search-button");
      const params = new URLSearchParams(new FormData(searchForm));
      const result = await ServiceHubAjax.request(`/Services/SearchData?${params.toString()}`, { button });
      if (!result.success) {
        ServiceHubAjax.showNotification("danger", result.message || "Search failed.");
        return;
      }

      const payload = result.data;
      const count = document.getElementById("service-result-count");
      if (count) {
        count.textContent = `${payload.totalCount} service${payload.totalCount === 1 ? "" : "s"}`;
      }

      const services = payload.services || [];
      if (services.length === 0) {
        results.innerHTML = `<div class="col-12"><div class="alert alert-light border mb-0">No active services match this search.</div></div>`;
        return;
      }

      results.innerHTML = services.map((service) => `
        <div class="col-md-6">
          <article class="card h-100 shadow-sm border-0">
            <div class="card-body d-flex flex-column">
              <span class="badge text-bg-light border align-self-start mb-2">${escapeHtml(service.category)}</span>
              <h2 class="h5">${escapeHtml(service.serviceName)}</h2>
              <p class="text-muted small flex-grow-1">${escapeHtml(service.description || "No description provided.")}</p>
              <p class="mb-1"><strong>${escapeHtml(service.providerName)}</strong></p>
              <p class="mb-3">$${escapeHtml(service.priceFormatted)} · ${service.estimatedDurationMinutes} min</p>
              <a class="btn btn-outline-primary mt-auto" href="/Services/${service.id}">View details</a>
            </div>
          </article>
        </div>
      `).join("");
    });
  }

  document.querySelectorAll("form.js-booking-action").forEach((form) => {
    form.addEventListener("submit", async (event) => {
      if (!window.ServiceHubAjax) {
        return;
      }

      event.preventDefault();
      const button = form.querySelector('button[type="submit"]');
      const result = await ServiceHubAjax.request(form.action, {
        method: "POST",
        body: new FormData(form),
        button
      });

      if (result.success) {
        const message = result.data.message || "Saved.";
        ServiceHubAjax.showNotification("success", message);
        const confirmForm = form.id === "confirm-booking-form";
        if (confirmForm && result.data.id) {
          window.location.assign(`/Customer/Bookings/${result.data.id}`);
          return;
        }

        window.setTimeout(() => window.location.reload(), 600);
        return;
      }

      ServiceHubAjax.showNotification("danger", result.message || "The request was not completed.");
    });
  });

  function escapeHtml(value) {
    return String(value ?? "")
      .replaceAll("&", "&amp;")
      .replaceAll("<", "&lt;")
      .replaceAll(">", "&gt;")
      .replaceAll('"', "&quot;")
      .replaceAll("'", "&#39;");
  }
});
