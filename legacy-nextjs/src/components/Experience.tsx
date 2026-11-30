import Section from "./Section";
import { experiences } from "@/data/profile";

export default function Experience() {
  return (
    <Section id="experience" title="Pengalaman">
      <ol className="space-y-8 border-l border-line pl-6">
        {experiences.map((e) => (
          <li key={e.title + e.org}>
            <p className="text-sm text-muted">{e.period}</p>
            <h3 className="text-lg font-semibold">
              {e.title} <span className="text-muted">· {e.org}</span>
            </h3>
            <ul className="mt-2 list-disc pl-5 text-muted">
              {e.points.map((pt, i) => <li key={i}>{pt}</li>)}
            </ul>
          </li>
        ))}
      </ol>
    </Section>
  );
}
