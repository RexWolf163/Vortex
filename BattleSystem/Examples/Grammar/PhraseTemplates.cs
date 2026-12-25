using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using Vortex.Core.LocalizationSystem;
using Vortex.Core.LocalizationSystem.Bus;

namespace Vortex.BattleSystem.Examples.Grammar
{
    /// <summary>Результат сборки фразы</summary>
    public enum PhraseBuildResult
    {
        /// <summary>Текст собран</summary>
        Ok,

        /// <summary>Фраза помечена Ignore — текста нет, это не ошибка</summary>
        Ignored,

        /// <summary>Сборка невозможна — ошибка в лог, текста нет</summary>
        Error
    }

    /// <summary>
    /// Как звучит фраза: ключ фразы → ключ локализации шаблона. Ignore — фраза не выводится (без ошибки)
    /// </summary>
    [Serializable]
    public class PhraseTemplate
    {
        [SerializeField] private string phraseKey;

        [SerializeField, Tooltip("Ключ локализации шаблона. Слоты — {Имя.Слота}")]
        private string templateKey;

        [SerializeField, Tooltip("Фраза не выводится, без ошибки")]
        private bool ignore;

        public string PhraseKey => phraseKey;

        public string TemplateKey => templateKey;

        public bool Ignore => ignore;

        public PhraseTemplate()
        {
        }

        public PhraseTemplate(string phraseKey, string templateKey, bool ignore = false)
        {
            this.phraseKey = phraseKey;
            this.templateKey = templateKey;
            this.ignore = ignore;
        }
    }

    /// <summary>Цвет подстановок одного типа (тега)</summary>
    [Serializable]
    public class TagColor
    {
        [SerializeField] private string tag;

        [SerializeField] private Color color = Color.white;

        public string Tag => tag;

        public Color Color => color;

        public TagColor()
        {
        }

        public TagColor(string tag, Color color)
        {
            this.tag = tag;
            this.color = color;
        }
    }

    /// <summary>
    /// Набор фраз одного домена: шаблоны, цвета подстановок по тегам, разделитель списков. Экземпляр держит ассет домена.
    /// Сборка (<see cref="Build"/>) — чистая операция: тот же запрос на том же языке всегда даёт тот же текст.
    /// <list type="bullet">
    /// <item>Шаблон — перевод ключа шаблона на текущий язык; слоты <c>{Имя.Слота}</c> заменяются подстановками запроса.</item>
    /// <item>Подстановка: ключ — перевод, число и готовый текст — как есть, список ключей — переводы через разделитель
    /// (ключ разделителя не задан — «, »). Тег с цветом в наборе — подстановка в <c>&lt;color&gt;</c>.</item>
    /// <item>Ошибка (в лог, текста нет): фразы нет в наборе; шаблон не задан без Ignore; у шаблона нет перевода; слот
    /// шаблона без подстановки.</item>
    /// </list>
    /// </summary>
    [Serializable]
    public class PhraseTemplates
    {
        private static readonly Regex Slot = new(@"\{([^{}]+)\}", RegexOptions.Compiled);

        [SerializeField] private PhraseTemplate[] templates = new PhraseTemplate[0];

        [SerializeField] private TagColor[] tagColors = new TagColor[0];

        [SerializeField, Tooltip("Ключ локализации разделителя списков. Пусто — «, »")]
        private string listSeparatorKey;

        public IReadOnlyList<PhraseTemplate> Templates => templates;

        public PhraseTemplates()
        {
        }

        public PhraseTemplates(PhraseTemplate[] templates, TagColor[] tagColors)
        {
            this.templates = templates;
            this.tagColors = tagColors;
        }

        public PhraseBuildResult Build(PhraseRequest request, out string text)
        {
            text = null;
            var template = Find(request.PhraseKey);
            if (template == null)
                return Fail(request, "фразы нет в наборе шаблонов");
            if (template.Ignore)
                return PhraseBuildResult.Ignored;
            if (string.IsNullOrEmpty(template.TemplateKey))
                return Fail(request, "шаблон не задан, а Ignore не стоит");
            if (!Localization.HasTranslate(template.TemplateKey))
                return Fail(request, $"нет перевода шаблона «{template.TemplateKey}»");

            string missing = null;
            var result = Slot.Replace(template.TemplateKey.Translate(), match =>
            {
                var slot = match.Groups[1].Value;
                if (request.TryGet(slot, out var param))
                    return Paint(Render(param), param.Tag);
                missing ??= slot;
                return string.Empty;
            });
            if (missing != null)
                return Fail(request, $"слот {{{missing}}} без подстановки");

            text = result;
            return PhraseBuildResult.Ok;
        }

        private PhraseTemplate Find(string phraseKey)
        {
            foreach (var template in templates)
                if (template != null && template.PhraseKey == phraseKey)
                    return template;
            return null;
        }

        private string Render(PhraseParam param)
        {
            switch (param.Kind)
            {
                case PhraseValueKind.Number:
                    return param.Number.ToString();
                case PhraseValueKind.Text:
                    return param.Key;
                case PhraseValueKind.KeyList:
                    if (param.Keys == null)
                        return string.Empty;
                    var separator = string.IsNullOrEmpty(listSeparatorKey) ? ", " : listSeparatorKey.Translate();
                    var builder = new StringBuilder();
                    for (var i = 0; i < param.Keys.Count; i++)
                    {
                        if (i > 0)
                            builder.Append(separator);
                        builder.Append(param.Keys[i].Translate());
                    }

                    return builder.ToString();
                default:
                    return string.IsNullOrEmpty(param.Key) ? string.Empty : param.Key.Translate();
            }
        }

        private string Paint(string value, string tag)
        {
            if (string.IsNullOrEmpty(tag))
                return value;
            foreach (var tagColor in tagColors)
                if (tagColor != null && tagColor.Tag == tag)
                    return $"<color=#{ColorUtility.ToHtmlStringRGBA(tagColor.Color)}>{value}</color>";
            return value;
        }

        private static PhraseBuildResult Fail(PhraseRequest request, string reason)
        {
            Debug.LogError($"[Grammar] Фраза «{request.PhraseKey}» не собрана: {reason}.");
            return PhraseBuildResult.Error;
        }
    }
}
