type UnderConstructionProps = {
  title: string;
  description?: string;
};

export function UnderConstruction({ title, description }: UnderConstructionProps) {
  return (
    <div className="flex h-full flex-col items-center justify-center rounded-3xl border border-dashed border-slate-300 bg-white p-12 text-center">
      <span className="mb-4 text-4xl">🚧</span>
      <h2 className="text-2xl font-semibold text-slate-900">{title}</h2>
      {description ? (
        <p className="mt-3 max-w-xl text-sm text-slate-500">{description}</p>
      ) : (
        <p className="mt-3 max-w-xl text-sm text-slate-500">
          Раздел в разработке. Скоро здесь появится полноценный функционал.
        </p>
      )}
    </div>
  );
}
