import { PresenceOverlay } from './presence-overlay';

describe('PresenceOverlay', () => {
  const fetched = [
    { id: 'a', online: false },
    { id: 'b', online: true },
  ];

  it('mantém a presença de eventos sobre dados buscados antes deles', () => {
    const overlay = new PresenceOverlay();
    overlay.record('a', true);

    expect(overlay.apply(fetched, (p) => p.id)).toEqual([
      { id: 'a', online: true },
      { id: 'b', online: true },
    ]);
  });

  it('após reset, o estado buscado volta a valer', () => {
    const overlay = new PresenceOverlay();
    overlay.record('b', false);
    overlay.reset();

    expect(overlay.apply(fetched, (p) => p.id)).toEqual(fetched);
  });
});
