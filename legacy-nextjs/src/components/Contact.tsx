import Section from "./Section";
import { profile } from "@/data/profile";

export default function Contact() {
  return (
    <Section id="contact" title="Kontak">
      <h3 className="text-3xl font-bold">Mari berkolaborasi.</h3>
      <p className="mt-3 text-muted">Terbuka untuk proyek, magang, dan diskusi.</p>
      <a href={`mailto:${profile.email}`} className="mt-6 inline-block text-xl text-accent underline">
        {profile.email}
      </a>
      <ul className="mt-6 flex gap-6 text-muted">
        {profile.socials.map((s) => (
          <li key={s.label}>
            <a href={s.href} target="_blank" className="hover:text-fg">{s.label}</a>
          </li>
        ))}
      </ul>
    </Section>
  );
}
