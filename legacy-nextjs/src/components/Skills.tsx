import Section from "./Section";
import { skills } from "@/data/profile";

export default function Skills() {
  return (
    <Section id="skills" title="Keahlian">
      <div className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
        {skills.map((s) => (
          <div key={s.group} className="rounded-lg border border-line bg-card p-5">
            <h3 className="mb-3 font-semibold">{s.group}</h3>
            <div className="flex flex-wrap gap-2">
              {s.items.map((it) => (
                <span key={it} className="rounded bg-bg px-2 py-1 text-sm text-muted">{it}</span>
              ))}
            </div>
          </div>
        ))}
      </div>
    </Section>
  );
}
