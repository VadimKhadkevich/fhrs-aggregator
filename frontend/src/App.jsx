import { useEffect, useState } from "react";

export default function App() {
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    const controller = new AbortController();

    async function loadGreeting() {
      try {
        const response = await fetch("/api/hello", {
          signal: controller.signal,
        });
        if (!response.ok) {
          throw new Error(`The API returned ${response.status}.`);
        }

        const data = await response.json();
        setMessage(data.message);
      } catch (requestError) {
        if (requestError.name !== "AbortError") {
          setError(requestError.message || "Unable to connect to the API.");
        }
      }
    }

    loadGreeting();
    return () => controller.abort();
  }, []);

  return (
    <main className="page">
      <section className="card" aria-labelledby="page-title">
        <div className="eyebrow">
          <span className="status-dot" aria-hidden="true" />
          .NET 10 + React demo
        </div>
        <h1 id="page-title">FHRS Aggregator</h1>
        <p className="description">
          A simple frontend connected to its backend API.
        </p>
        <div className={`response ${error ? "response-error" : ""}`} role="status">
          {error || message || "Connecting to the API…"}
        </div>
        <p className="endpoint">
          <span>GET</span> /api/hello
        </p>
      </section>
    </main>
  );
}
