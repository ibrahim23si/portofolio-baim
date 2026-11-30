export default function Section({
  id,
  title,
  children,
}: {
  id: string;
  title: string;
  children: React.ReactNode;
}) {
  return (
    <section id={id} className="scroll-mt-20 border-t border-line py-20">
      <h2 className="mb-8 text-sm font-semibold uppercase tracking-widest text-accent">
        {title}
      </h2>
      {children}
    </section>
  );
}
