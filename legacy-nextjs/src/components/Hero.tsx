import { profile } from "@/data/profile";

export default function Hero() {
  return (
    <section className="flex min-h-[80vh] flex-col justify-center py-20">
      <p className="mb-4 text-muted">Halo, saya</p>
      <h1 className="text-5xl font-bold tracking-tight md:text-7xl">
        {profile.name} <span className="text-muted">({profile.nickname})</span>
      </h1>
      <p className="mt-4 text-xl text-accent">{profile.role}</p>
      <p className="mt-6 max-w-2xl text-lg text-muted">{profile.tagline}</p>
      <div className="mt-10 flex gap-4">
        <a href="#projects" className="rounded-md bg-accent px-5 py-3 font-medium text-white hover:opacity-90">
          Lihat Proyek
        </a>
        <a href={profile.cvUrl} className="rounded-md border border-line px-5 py-3 font-medium hover:bg-card">
          Unduh CV
        </a>
      </div>
    </section>
  );
}
