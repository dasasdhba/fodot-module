using System;
using System.Collections.Generic;
using Godot;

namespace Moon;

public abstract partial class DrawParticles2D : DrawProcess2D
{
    [ExportCategory("DrawParticles2D")]
    [Export]
    public bool Emitting { get; set; } = false;

    [Export(PropertyHint.Range, "0.001,1,or_greater,suffix:s")]
    public double Interval { get; set; } = 0.02d;

    /// <summary>
    /// Yield particle process calls here.
    /// </summary>
    protected abstract IEnumerable<Func<double, bool>> ParticleSetup();

    /// <summary>
    /// Increase 1 for each particle setup calls. Clear up when not emitting.
    /// </summary>
    protected int ParticleIndex { get; private set; }

    public DrawParticles2D() : base()
    {
        Ready += () =>
        {
            this.ActionRepeat(Interval, () =>
            {
                if (Emitting)
                {
                    foreach (var f in ParticleSetup())
                        AddDrawProcess(f);
                    ParticleIndex++;
                }
                else
                {
                    ParticleIndex = 0;
                }
            }, ProcessCallback == Draw2DProcessCallback.Physics);
        };
    }
}
