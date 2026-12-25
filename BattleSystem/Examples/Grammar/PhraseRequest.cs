using System.Collections.Generic;

namespace Vortex.BattleSystem.Examples.Grammar
{
    /// <summary>
    /// Что сказать: ключ фразы в наборе шаблонов и подстановки по слотам шаблона. Собирается вызывающим на каждую сборку
    /// текста и не хранится — хранить нужно данные, из которых он собран (пересборка при смене языка)
    /// </summary>
    public class PhraseRequest
    {
        public string PhraseKey { get; }

        private readonly List<PhraseParam> _params = new();

        public IReadOnlyList<PhraseParam> Params => _params;

        public PhraseRequest(string phraseKey) => PhraseKey = phraseKey;

        /// <summary>Добавить подстановку; слот уже задан — заменяется</summary>
        public PhraseRequest With(PhraseParam param)
        {
            var index = _params.FindIndex(p => p.Slot == param.Slot);
            if (index >= 0)
                _params[index] = param;
            else
                _params.Add(param);
            return this;
        }

        internal bool TryGet(string slot, out PhraseParam param)
        {
            foreach (var p in _params)
                if (p.Slot == slot)
                {
                    param = p;
                    return true;
                }

            param = default;
            return false;
        }
    }
}
