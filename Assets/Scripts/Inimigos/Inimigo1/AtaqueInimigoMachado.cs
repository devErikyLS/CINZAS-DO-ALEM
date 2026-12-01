using UnityEngine;

namespace Game.Enemies
{
    [RequireComponent(typeof(Combate.AtaqueCorpoACorpo2D))]
    public sealed class AtaqueInimigoMachado : MonoBehaviour
    {
        private Combate.AtaqueCorpoACorpo2D ataqueCorpoACorpo;
        private Combate.Vida alvoVida;

        private void Awake()
        {
            ataqueCorpoACorpo = GetComponent<Combate.AtaqueCorpoACorpo2D>();
        }

        public void DefinirAlvo(Combate.Vida alvo)
        {
            alvoVida = alvo;
            if (ataqueCorpoACorpo != null)
                ataqueCorpoACorpo.DefinirAlvo(alvo);
        }

        public void TentarAtacar(float direcao)
        {
            if (ataqueCorpoACorpo != null && alvoVida != null && !alvoVida.EstaMorto)
                ataqueCorpoACorpo.TentarAtacar(new Vector2(direcao, 0f));
        }
    }
}
