import Section from "./Section";
import { projects } from "@/data/profile";

export default function Projects() {
  return (
    <Section id="projects" title="Proyek">
      <div className="grid gap-6 md:grid-cols-2">
        {projects.map((p) => (
          <article key={p.title} className="flex flex-col rounded-lg border border-line bg-card p-6 transition hover:border-accent">
            <h3 className="text-xl font-semibold">{p.title}</h3>
            <p className="mt-2 flex-1 text-muted">{p.description}</p>
            <div className="mt-4 flex flex-wrap gap-2">
              {p.tags.map((t) => (
                <span key={t} className="text-xs text-accent">#{t}</span>
              ))}
            </div>
            {(p.href || p.repo) && (
              <div className="mt-4 flex gap-4 text-sm">
                {p.href && <a href={p.href} target="_blank" className="underline">Demo</a>}
                {p.repo && <a href={p.repo} target="_blank" className="underline">Repo</a>}
              </div>
            )}
          </article>
        ))}
      </div>
    </Section>
  );
}
