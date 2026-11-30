import Section from "./Section";
import { profile } from "@/data/profile";

export default function About() {
  return (
    <Section id="about" title="Tentang Saya">
      <div className="max-w-3xl space-y-4 text-lg text-muted">
        {profile.about.map((p, i) => <p key={i}>{p}</p>)}
        <p className="text-sm">📍 {profile.location}</p>
      </div>
    </Section>
  );
}
