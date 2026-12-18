using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Pulling for spools that may take TWO colours (double colour spools). A normal spool has one open colour, so these
    /// behave exactly like the plain calls with its colour. A double spool tries the colour it pulled last first, so its
    /// strand keeps going, then the other one.
    /// </summary>
    public sealed partial class GameplayController
    {
        private const int ColorChoices = 2;

        /// <summary>Any exposed cube (any side) of a colour this spool still wants.</summary>
        private bool HasExposedFor(Spool spool)
        {
            for (int order = 0; order < ColorChoices; order++)
            {
                int color = spool.OpenColor(order);
                if (color >= 0 && _figure.HasExposed(color))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Takes the best cube that FACES the player, of a colour this spool still wants.</summary>
        private bool TryTakeVisibleFor(Spool spool, Vector3 near, out YarnCube cube)
        {
            for (int order = 0; order < ColorChoices; order++)
            {
                int color = spool.OpenColor(order);
                if (color >= 0 && _figure.TryTakeVisible(color, near, _viewTransform.position, spool.PullPoint.position,
                        _config.VisibleFacingDot, out cube))
                {
                    return true;
                }
            }

            cube = null;
            return false;
        }

        /// <summary>Takes the nearest exposed cube (any side) of a colour this spool still wants.</summary>
        private bool TryTakeExposedFor(Spool spool, Vector3 near, out YarnCube cube)
        {
            for (int order = 0; order < ColorChoices; order++)
            {
                int color = spool.OpenColor(order);
                if (color >= 0 && _figure.TryTakeExposed(color, near, _viewTransform.position, spool.PullPoint.position, out cube))
                {
                    return true;
                }
            }

            cube = null;
            return false;
        }

        /// <summary>Finds (does not take) the nearest exposed cube of a colour this spool still wants.</summary>
        private bool TryFindExposedFor(Spool spool, Vector3 near, out YarnCube cube)
        {
            for (int order = 0; order < ColorChoices; order++)
            {
                int color = spool.OpenColor(order);
                if (color >= 0 && _figure.TryFindExposed(color, near, out cube))
                {
                    return true;
                }
            }

            cube = null;
            return false;
        }

        /// <summary>The full spool bursts into dots of its colour - a double spool into dots of both its colours.</summary>
        private void BurstDots(Spool spool)
        {
            Vector3 at = _rack.GetSlotPosition(spool.RackSlot);
            if (spool.IsDuo)
            {
                _fx.SpoolDone(at, _palette.GetColor(spool.ColorIndex), _palette.GetColor(spool.SecondColor));
                return;
            }

            _fx.SpoolDone(at, _palette.GetColor(spool.ColorIndex));
        }
    }
}
