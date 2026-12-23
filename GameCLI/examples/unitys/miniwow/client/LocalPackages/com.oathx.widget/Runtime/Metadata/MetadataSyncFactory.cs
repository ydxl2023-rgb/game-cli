using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Oathx.Widget
{
    public interface ISyncAction
    {
        void Sync(string propertyName, object value, Property property, Component component);
        void UnSync(Property property);
    }

    /// <summary>
    /// 
    /// </summary>
    [Binding(typeof(RectTransform))]
    public class SyncVisible : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            var targetGo = component.gameObject;
            if (!targetGo)
                throw new System.NullReferenceException(propertyName);

            if (value is Boxed<bool> c)
            {
                targetGo.SetActive(c.value);
            }
            else
            {
                throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<bool>)}");
            }
        }

        public void UnSync(Property property)
        {

        }
    }

    /// <summary>Bind a path without taking ownership of images supplied by the prefab.</summary>
    [Binding(typeof(Image))]
    public class SyncImage : ISyncAction
    {
        /// <summary>Replace the sprite only when its new address resolves.</summary>
        /// <param name="propertyName">Bound field name.</param>
        /// <param name="value">Sprite path or null to clear.</param>
        /// <param name="property">Metadata owner.</param>
        /// <param name="component">Target image.</param>
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (!(component is Image image))
                throw new System.ArgumentNullException(propertyName);
            if (value != null && !(value is string))
                throw new System.InvalidCastException(propertyName);

            ImageBinding.Bind(image, property, (string)value, null, false);
        }

        /// <summary>Release only this binding.</summary>
        /// <param name="property">Metadata owner.</param>
        public void UnSync(Property property)
        {
            ImageBinding.Release(property);
        }
    }

    [Binding(typeof(Image))]
    public class SyncImageAmount : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Image c)
            {
                if (value is Boxed<float> amount)
                {
                    c.fillAmount = amount.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(string)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"Bind type error " +
                    $"{typeof(SyncImageAmount).Name} sync only support Image");
            }
        }

        public void UnSync(Property property)
        {
           
        }
    }

    [Binding(typeof(Text))]
    public class SyncText : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Text c)
            {
                c.text = value.ToString();
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Text] do not match");
            }
        }

        public void UnSync(Property property)
        {
            
        }
    }

#if !USE_OLD_TEXT
    [Binding(typeof(TMPro.TextMeshProUGUI))]
    public class SyncTextMeshPro : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is TMPro.TextMeshProUGUI c)
            {
                c.text = value.ToString();
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [TextMeshProUGUI] do not match");
            }
        }

        public void UnSync(Property property)
        {

        }
    }
#endif

    
    [Binding(typeof(CanvasGroup))]
    public class SyncAlpha : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is CanvasGroup c)
            {
                if (value is Boxed<float> v)
                    c.alpha = v.value;
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<float>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [CanvasGroup] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    [Binding(typeof(Graphic))]
    public class SyncColor : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Graphic c)
            {
                if (value is Boxed<Color> v)
                {
                    c.color = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<UnityEngine.Color>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Graphic] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    /// <summary>Bind a texture by its original address.</summary>
    [Binding(typeof(RawImage))]
    public class SyncRawImage : ISyncAction
    {
        /// <summary>Replace the texture after loading succeeds.</summary>
        /// <param name="propertyName">Bound field name.</param>
        /// <param name="value">Texture path or null to clear.</param>
        /// <param name="property">Metadata owner.</param>
        /// <param name="component">Target image.</param>
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (!(component is RawImage image))
                throw new System.ArgumentNullException(propertyName);
            if (value != null && !(value is string))
                throw new System.InvalidCastException(propertyName);

            ImageBinding.Bind(image, property, (string)value, null, false);
        }

        /// <summary>Release only this binding.</summary>
        /// <param name="property">Metadata owner.</param>
        public void UnSync(Property property)
        {
            ImageBinding.Release(property);
        }
    }

    [Binding(typeof(RawImage))]
    public class SyncTexture : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is RawImage c)
            {
                if (value is Texture texture)
                {
                    c.texture = texture;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Texture)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [SyncTexture] do not match");
            }
        }

        public void UnSync(Property property)
        {
  
        }
    }

    [Binding(typeof(Animator))]
    public class SyncAnimator : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Animator c)
            {
                if (value is string clip)
                {
                    c.enabled = true;

                    // force play animation clip
                    c.Play(clip);
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Texture)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Animator] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }


    /// <summary>Bind a path or borrow an externally owned sprite.</summary>
    [Binding(typeof(Image))]
    public class SyncSprite : ISyncAction
    {
        /// <summary>Keep the previous image visible during a replacement.</summary>
        /// <param name="propertyName">Bound field name.</param>
        /// <param name="value">Sprite, address or null to clear.</param>
        /// <param name="property">Metadata owner.</param>
        /// <param name="component">Target image.</param>
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (!(component is Image image))
                throw new System.InvalidOperationException("Sprite binding requires an Image: " + propertyName);
            if (value != null && !(value is string) && !(value is Sprite))
                throw new System.InvalidCastException("Sprite binding requires a Sprite or path: " + propertyName);

            ImageBinding.Bind(image, property, value as string, value as Sprite, true);
        }

        /// <summary>Cancel only this synchronizer's outstanding sprite requests.</summary>
        public void ClearPending()
        {
            ImageBinding.ClearPending(this);
        }

        /// <summary>Invalidate late loads and release the current owner.</summary>
        /// <param name="property">Released metadata binding.</param>
        public void UnSync(Property property)
        {
            ImageBinding.Release(property);
        }
    }

    /// <summary>Track one displayed asset and its optional replacement per bound graphic.</summary>
    internal sealed class ImageBinding
    {
        /// <summary>Bindings are shared by sprite and image synchronizers targeting the same component.</summary>
        private static readonly Dictionary<Graphic, ImageBinding> bindings = new Dictionary<Graphic, ImageBinding>();

        /// <summary>Metadata binding allowed to release this graphic.</summary>
        private Property owner;

        /// <summary>Exact entry currently held by this graphic.</summary>
        private UIAsset current;

        /// <summary>Normalized path of the active request, cleared on completion or cancellation.</summary>
        private string pending;

        /// <summary>Distinguish repeated addresses following an intervening replacement.</summary>
        private int request;

        /// <summary>Graphic currently using the asset.</summary>
        private Graphic target;

        /// <summary>Whether this binding hides an unresolved empty sprite.</summary>
        private bool manageVisibility;

#if UNITY_2022_2_OR_NEWER
        /// <summary>Handle destruction of an individual graphic while its widget remains alive.</summary>
        private System.Threading.CancellationTokenRegistration destruction;
#endif

        /// <summary>Coalesce repeated requests and keep the old owner until the replacement succeeds.</summary>
        /// <param name="graphic">Target graphic.</param>
        /// <param name="property">Metadata owner.</param>
        /// <param name="path">Requested address, if any.</param>
        /// <param name="sprite">Borrowed sprite for direct assignments.</param>
        /// <param name="visibility">Whether to manage empty sprite visibility.</param>
        internal static void Bind(Graphic graphic, Property property, string path, Sprite sprite, bool visibility)
        {
            if (!graphic)
                return;

            if (!bindings.TryGetValue(graphic, out var binding))
            {
                binding = new ImageBinding { target = graphic };
                bindings.Add(graphic, binding);
                // A prefab preview does not belong to the first bound model.
                if (visibility && graphic is Image preview && !string.IsNullOrEmpty(path))
                    preview.sprite = null;

#if UNITY_2022_2_OR_NEWER
                binding.destruction = graphic.destroyCancellationToken.Register(binding.Dispose);
#endif
            }

            binding.owner = property;
            binding.manageVisibility = visibility;
            if (string.IsNullOrEmpty(path))
            {
                binding.pending = null;
                binding.Assign(sprite, null);

                return;
            }

            string address = path.ToLowerInvariant();
            if (binding.pending == address)
                return;

            var resources = UIResourceManager.GetSingleton();
            var held = binding.current;
            if (held != null && held.name == address && held.obj
                && ReferenceEquals(resources.GetLoadedAsset(address, held.obj), held))
            {
                binding.pending = null;
                binding.Assign(held.obj, held);

                return;
            }

            int identity = ++binding.request;
            binding.pending = address;
            if (visibility && graphic is Image image && !image.sprite)
                image.enabled = false;

            if (graphic is RawImage)
                resources.LoadAsync<Texture>(address, Complete);
            else
                resources.LoadAsync<Sprite>(address, Complete);

            /// <summary>Return every late acquisition, including cancelled consumers of a shared request.</summary>
            /// <param name="value">Terminal resource result.</param>
            void Complete(Object value)
            {
                var asset = resources.GetLoadedAsset(address, value);
                if (!graphic || binding.pending != address || binding.request != identity)
                {
                    resources.Release(asset);

                    return;
                }

                binding.pending = null;
                if (value)
                    binding.Assign(value, asset);
            }
        }

        /// <summary>Release only components still owned by the retiring metadata.</summary>
        /// <param name="property">Retiring metadata.</param>
        internal static void Release(Property property)
        {
            foreach (var component in property.components)
            {
                if (component is Graphic graphic && bindings.TryGetValue(graphic, out var binding)
                    && ReferenceEquals(property, binding.owner))
                {
                    binding.Dispose();
                    if (graphic && binding.manageVisibility)
                    {
                        var image = (Image)graphic;
                        image.sprite = null;
                        image.enabled = false;
                    }
                }
            }
        }

        /// <summary>Invalidate pending results without detaching displayed assets or destruction callbacks.</summary>
        /// <param name="sender">Synchronizer cancelling its own requests.</param>
        internal static void ClearPending(SyncSprite sender)
        {
            foreach (var binding in bindings.Values)
            {
                if (binding.pending != null && ReferenceEquals(binding.owner.action, sender))
                    binding.pending = null;
            }
        }

        /// <summary>Detach destruction callbacks at the resource session boundary.</summary>
        internal static void Clear()
        {
            foreach (var binding in bindings.Values)
            {
                binding.pending = null;
#if UNITY_2022_2_OR_NEWER
                binding.destruction.Dispose();
#endif
            }

            bindings.Clear();
        }

        /// <summary>Transfer ownership after resolving the next object.</summary>
        /// <param name="value">New image or texture.</param>
        /// <param name="asset">Newly acquired entry, null for a borrowed sprite.</param>
        private void Assign(Object value, UIAsset asset)
        {
            var old = current;
            current = asset;
            if (target is Image image)
            {
                image.sprite = value as Sprite;
                if (manageVisibility && image)
                    image.enabled = image.sprite;
            }
            else
            {
                ((RawImage)target).texture = value as Texture;
            }

            if (!ReferenceEquals(old, asset))
                UIResourceManager.GetSingleton().Release(old);
        }

        /// <summary>Invalidate this binding before returning its last displayed asset.</summary>
        private void Dispose()
        {
            bindings.Remove(target);
            pending = null;
#if UNITY_2022_2_OR_NEWER
            destruction.Dispose();
#endif
            UIResourceManager.GetSingleton().Release(current);
            current = null;
        }
    }

    [Binding(typeof(Graphic))]
    public class SyncRaycast : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Graphic c)
            {
                if (value is Boxed<bool> v)
                {
                    c.raycastTarget = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<bool>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Graphic] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    [Binding(typeof(Canvas))]
    public class SyncSortingOrder : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Canvas c)
            {
                if (value is Boxed<int> v)
                {
                    c.sortingOrder = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<int>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Canvas] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    [Binding(typeof(RectTransform))]
    public class SyncScale : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is RectTransform c)
            {
                if (value is Boxed<Vector3> v)
                {
                    c.localScale = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<Vector3>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [RectTransform] do not match");
            }
        }

        public void UnSync(Property property)
        {
            foreach (var component in property.components)
            {
                if (component is RectTransform c)
                {
                    c.localScale = Vector3.one;
                }
            }
        }
    }

    [Binding(typeof(RectTransform))]
    public class SyncSizeDelta : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is RectTransform c)
            {
                if (value is Boxed<Vector2> v)
                {

                    c.sizeDelta = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<Vector2>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [RectTransform] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    [Binding(typeof(RectTransform))]
    public class SyncAnchoredPosition : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is RectTransform c)
            {
                if (value is Boxed<Vector2> v)
                {
                    c.anchoredPosition = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<Vector2>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [RectTransform] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    [Binding(typeof(RectTransform))]
    public class SyncQuaternion : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is RectTransform c)
            {
                if (value is Boxed<Quaternion> v)
                {
                    c.rotation = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<UnityEngine.Quaternion>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [RectTransform] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    [Binding(typeof(RectTransform))]
    public class SyncEulerAngles : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is RectTransform c)
            {
                if (value is Boxed<Vector3> v)
                {
                    c.eulerAngles = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<Vector3>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [RectTransform] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    [Binding(typeof(RectTransform))]
    public class SyncPosition : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is RectTransform c)
            {
                if (value is Boxed<Vector3> v)
                {
                    c.position = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<Vector3>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [RectTransform] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }


    [Binding(typeof(RectTransform))]
    public class SyncLocalPosition : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is RectTransform c)
            {
                if (value is Boxed<Vector3> v)
                {
                    c.localPosition = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<Vector3>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [RectTransform] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    [Binding(typeof(Text))]
    public class SyncDate : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Text c)
            {
                if (value is Boxed<long> v)
                {
                    System.DateTime dt = new System.DateTime(v.value);
                    c.text = dt.ToShortTimeString();
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<long>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Text] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    [Binding(typeof(Slider))]
    public class SyncSlider : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Slider c)
            {
                if (value is Boxed<float> v)
                {
                    c.value = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<float>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Slider] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    public delegate bool SliderChange(Slider sender, float value);

    [Binding(typeof(Slider))]
    public class SyncSliderChange : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Slider c)
            {
                if (value is SliderChange e)
                {
                    c.onValueChanged.AddListener((v) => {
                        e.Invoke(c, v);
                    });
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure" +
                        $" Invalid cast {value.GetType()} to {typeof(SliderChange).Name}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Slider] do not match");
            }
        }

        public void UnSync(Property property)
        {
            foreach (var component in property.components)
            {
                if (component is Slider c)
                {
                    c.onValueChanged.RemoveAllListeners();
                }
            }
        }
    }

    [Binding(typeof(Toggle))]
    public class SyncToggle : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Toggle c)
            {
                if (value is Boxed<bool> v)
                {
                    c.isOn = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure" +
                        $" Invalid cast {value.GetType()} to {typeof(Boxed<bool>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Toggle] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    public delegate bool ToggleChange(Toggle sender, bool value);
    
    [Binding(typeof(Toggle))]
    public class SyncToggleChange : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Toggle c)
            {
                if (value is ToggleChange evt)
                {
                    c.onValueChanged.AddListener((v) => {
                        evt?.Invoke(c, v);
                    });
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure " +
                        $"Invalid cast {value.GetType()} to {typeof(ToggleChange).Name}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} " +
                    $"and synchronizer [Toggle] do not match");
            }
        }

        public void UnSync(Property property)
        {
            foreach (var component in property.components)
            {
                if (component is Toggle c)
                {
                    c.onValueChanged.RemoveAllListeners();
                }
            }
        }
    }

    [Binding(typeof(Metadata))]
    public class SyncMetadata : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            var widget = component.gameObject.GetComponent<IWidget>();
            if (!widget)
                throw new System.NullReferenceException($"{propertyName} missing component {typeof(IWidget).Name}");

            if (value != null)
            {
                if (value is VM vm)
                {
                    // if current widget ref VM, we must be unref the VM
                    var old = widget.GetVM();
                    if (old)
                    {
                        widget.Unref(old);
                    }
                        
                    widget.Ref(vm);
                }
            }
            else
            {
                // if current widget ref VM, we must be unref the VM
                var old = widget.GetVM();
                if (old)
                    widget.Unref(old);
            }
        }

        public void UnSync(Property property)
        {
            foreach (var component in property.components)
            {
                if (!component)
                    continue;

                var widget = component.GetComponent<IWidget>();
                var current = widget ? widget.GetVM() : null;
                if (current)
                    widget.Unref(current);
            }
        }
    }

    [Binding(typeof(Scrollbar))]
    public class SyncScrollbar : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Scrollbar c)
            {
                if (value is Boxed<float> v)
                {
                    c.value = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure " +
                        $"Invalid cast {value.GetType()} to {typeof(Boxed<float>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Scrollbar] do not match");
            }
        }

        public void UnSync(Property property)
        {
        }
    }

    public delegate bool ButtonClick(Button sender);

    [Binding(typeof(Button))]
    public class SyncClick : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Button button)
            {
                if (value is ButtonClick click)
                {
                    button.onClick.AddListener(() => click?.Invoke(button));
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure " +
                        $"Invalid cast {value.GetType()} to {typeof(ButtonClick).Name}");
                }  
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Button] do not match");
            }
        }

        public void UnSync(Property property)
        {
            foreach (var component in property.components)
            {
                if (component is Button c)
                {
                    c.onClick.RemoveAllListeners();
                }
            }
        }
    }

    [Binding(typeof(Button))]
    public class SyncInteractable : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Button button)
            {
                if (value is Boxed<bool> v)
                {
                    button.interactable = v.value;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Boxed<bool>)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Button] do not match");
            }
        }

        public void UnSync(Property property)
        {

        }
    }

    [Binding(typeof(Material))]
    public class SyncMaterial : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is Graphic c)
            {
                if (value is Material v)
                {
                    c.material = v;
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure Invalid cast {value.GetType()} to {typeof(Material)}");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Graphic] do not match");
            }
        }

        public void UnSync(Property property)
        {

        }
    }

    public enum ContainerOpCode
    {
        Added,
        Remove,
        Clear,
        Reset,
        Modify,
    }

    public delegate void ContainerChanged(IContainer sender, ContainerOpCode opCode, int index, VM element);

    /// <summary>
    /// 
    /// </summary>
    public interface IContainer : IEnumerable
    {
        event ContainerChanged containerChange;

        int Count { get;}

        /// <summary>
        /// Return the element at the specified index 
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        VM GetAt(int index);

        /// <summary>
        /// try convert list to Array, if failure then return false
        /// </summary>
        /// <param name="array"></param>
        /// <returns></returns>
        bool TryToArray(out VM[] array);
    }

    /// <summary>
    /// implement vm list
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class VList<T> : IContainer where T : VM
    {
        public event ContainerChanged containerChange;

        /// <summary>
        /// all elements
        /// </summary>
        protected List<T> elements;

        /// <summary>
        /// 
        /// </summary>
        public VList()
        {
            elements = new List<T>();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="capacity"></param>
        public VList(int capacity)
        {
            elements = new List<T>(capacity);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="contents"></param>
        public VList(List<T> contents)
        {
            elements = contents;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="contents"></param>
        public static implicit operator VList<T>(List<T> contents)
        {
            return new VList<T>(contents);
        }

        /// <summary>
        /// implement enumerator 
        /// </summary>
        /// <returns></returns>
        public IEnumerator GetEnumerator()
        {
            return elements.GetEnumerator();
        }

        /// <summary>
        /// implement base function
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public VM GetAt(int index)
        {
            return elements[index];
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public T this[int index]
        {
            get
            {
                return elements[index];
            }

            set
            {
                Set(index, value);
            }
        }

        /// <summary>
        /// get current container elements count
        /// </summary>
        public int Count
        {
            get { return elements.Count; }
        }

        /// <summary>
        /// force modify element object
        /// </summary>
        /// <param name="index"></param>
        /// <param name="element"></param>
        /// <returns></returns>
        private bool Set(int index, T element)
        {
            if (index < 0 || index >= elements.Count)
                return false;

            elements[index] = element;

            if (containerChange != null)
                containerChange.Invoke(this, ContainerOpCode.Modify, index, element);

            return true;
        }

        /// <summary>
        /// add new element
        /// </summary>
        /// <param name="element"></param>
        public void Add(T element)
        {
            elements.Add(element);

            if (containerChange != null)
                containerChange.Invoke(this, ContainerOpCode.Added, elements.Count - 1, element);
        }

        /// <summary>
        /// add new elements
        /// </summary>
        /// <param name="collection"></param>
        public void AddRange(IEnumerable<T> collection)
        {
            foreach(var element in collection)
            {
                Add(element);
            }
        }

        /// <summary>
        /// clear all elements
        /// </summary>
        public void Clear()
        {
            for(int index=0; index<elements.Count; index++)
            {
                if (containerChange != null)
                    containerChange.Invoke(this, ContainerOpCode.Remove, index, elements[index]);
            }

            elements.Clear();
        }

        /// <summary>
        /// check element 
        /// </summary>
        /// <param name="item"></param>
        /// <returns></returns>
        public bool Contains(T item)
        {
            return elements.Contains(item);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="array"></param>
        /// <param name="arrayIndex"></param>
        public void CopyTo(T[] array, int arrayIndex)
        {
            elements.CopyTo(array, arrayIndex);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="array"></param>
        public void CopyTo(T[] array)
        {
            elements.CopyTo(array);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="index"></param>
        /// <param name="array"></param>
        /// <param name="arrayIndex"></param>
        /// <param name="count"></param>
        public void CopyTo(int index, T[] array, int arrayIndex, int count)
        {
            elements.CopyTo(index, array, arrayIndex, count);
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="match"></param>
        /// <returns></returns>
        public bool Exists(System.Predicate<T> match)
        {
            return elements.Exists(match);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="match"></param>
        /// <returns></returns>
        public T Find(System.Predicate<T> match)
        {
            return elements.Find(match);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="match"></param>
        /// <returns></returns>
        public List<T> FindAll(System.Predicate<T> match)
        {
            return elements.FindAll(match);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="startIndex"></param>
        /// <param name="count"></param>
        /// <param name="match"></param>
        /// <returns></returns>
        public int FindIndex(int startIndex, int count, System.Predicate<T> match)
        {
            return elements.FindIndex(startIndex, count, match);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="startIndex"></param>
        /// <param name="match"></param>
        /// <returns></returns>
        public int FindIndex(int startIndex, System.Predicate<T> match)
        {
            return elements.FindIndex(startIndex, match);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="match"></param>
        /// <returns></returns>
        public int FindIndex(System.Predicate<T> match)
        {
            return elements.FindIndex(match);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="match"></param>
        /// <returns></returns>
        public T FindLast(System.Predicate<T> match)
        {
            return elements.FindLast(match);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="startIndex"></param>
        /// <param name="count"></param>
        /// <param name="match"></param>
        /// <returns></returns>
        public int FindLastIndex(int startIndex, int count, System.Predicate<T> match)
        {
            return elements.FindLastIndex(startIndex, count, match);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="startIndex"></param>
        /// <param name="match"></param>
        /// <returns></returns>
        public int FindLastIndex(int startIndex, System.Predicate<T> match)
        {
            return elements.FindLastIndex(startIndex, match);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="match"></param>
        /// <returns></returns>
        public int FindLastIndex(System.Predicate<T> match)
        {
            return elements.FindLastIndex(match);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="comparison"></param>
        public void Sort(System.Comparison<T> comparison)
        {
            elements.Sort(comparison);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="index"></param>
        /// <param name="count"></param>
        /// <param name="comparer"></param>
        public void Sort(int index, int count, IComparer<T> comparer)
        {
            elements.Sort(index, count, comparer);
        }

        /// <summary>
        /// 
        /// </summary>
        public void Sort()
        {
            elements.Sort();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="comparer"></param>
        public void Sort(IComparer<T> comparer)
        {
            elements.Sort(comparer);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public T[] ToArray()
        {
            return elements.ToArray();
        }

        public bool TryToArray(out VM[] array)
        {
            array = ToArray();
            return true;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="item"></param>
        /// <param name="index"></param>
        /// <param name="count"></param>
        /// <returns></returns>
        public int IndexOf(T item, int index, int count)
        {
            return elements.IndexOf(item, index, count);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="item"></param>
        /// <param name="index"></param>
        /// <returns></returns>
        public int IndexOf(T item, int index)
        {
            return elements.IndexOf(item, index);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="element"></param>
        public void Remove(T element)
        {
            var index = elements.IndexOf(element);
            if (index >= 0)
            {
                elements.RemoveAt(index);

                if (containerChange != null)
                    containerChange.Invoke(this, ContainerOpCode.Remove, index, element);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public bool RemoveAt(int index)
        {
            if (index < 0 || index >= elements.Count)
                return false;

            var element = elements[index];
            elements.RemoveAt(index);

            if (containerChange != null)
                containerChange.Invoke(this, ContainerOpCode.Remove, index, element);

            return true;
        }
    }

    [Binding(typeof(ScrollRect))]
    public class SyncScrollRect : ISyncAction
    {
        /// <summary>Track the exact list subscription and clones created by this property.</summary>
        /// <param name="propertyName">Bound field name.</param>
        /// <param name="value">List to present.</param>
        /// <param name="property">Metadata owner.</param>
        /// <param name="component">Target scroll view.</param>
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (!(component is ScrollRect target))
                throw new System.ArgumentNullException(propertyName);

            if (!(value is IContainer container))
            {
                property.SetListRelease(target, null);

                return;
            }

            var prefab = FindDefaultItemGo(target);
            var rows = new List<IWidget>(container.Count);
            property.SetListRelease(target, Release);
            container.containerChange += OnChanged;
            for (int index = 0; index < container.Count; index++)
                rows.Add(Add(target, prefab, container.GetAt(index)));

            /// <summary>Match the actual VM even when the view has reordered its children.</summary>
            /// <param name="sender">Source collection.</param>
            /// <param name="operation">Reported mutation.</param>
            /// <param name="index">Source index before layout sorting.</param>
            /// <param name="element">Affected row.</param>
            void OnChanged(IContainer sender, ContainerOpCode operation, int index, VM element)
            {
                if (operation == ContainerOpCode.Added)
                    rows.Add(Add(target, prefab, element));
                else if (operation == ContainerOpCode.Modify)
                {
                    // VList can sort without notification. Rebind only rows whose models changed.
                    for (int i = 0; i < rows.Count; i++)
                    {
                        var row = rows[i];
                        if (!row)
                            continue;

                        var previous = row.GetVM();
                        var model = sender.GetAt(i);
                        if (ReferenceEquals(previous, model))
                            continue;

                        if (previous)
                            row.Unref(previous);
                        if (model)
                            row.Ref(model);
                    }
                }
                else if (operation == ContainerOpCode.Remove)
                {
                    for (int i = 0; i < rows.Count; i++)
                    {
                        var row = rows[i];
                        if (!row || !ReferenceEquals(row.GetVM(), element))
                            continue;

                        rows.RemoveAt(i);
                        Remove(row);
                        break;
                    }
                }
            }

            /// <summary>Detach the source before unbinding any remaining children.</summary>
            void Release()
            {
                container.containerChange -= OnChanged;
                foreach (var row in rows)
                    Remove(row);
            }
        }

        /// <summary>Retire only the lists bound through this metadata property.</summary>
        /// <param name="property">Retiring metadata binding.</param>
        public void UnSync(Property property)
        {
            foreach (var component in property.components)
            {
                if (component is ScrollRect scroll)
                    property.SetListRelease(scroll, null);
            }
        }

        private GameObject FindDefaultItemGo(ScrollRect scroll)
        {
            for (int index=0; index<scroll.viewport.childCount; index++)
            {
                var trans = scroll.viewport.GetChild(index);
                if (trans)
                {
                    var component = trans.GetComponent<IWidget>();
                    if (component)
                        return trans.gameObject;
                }
            }

            throw new System.NullReferenceException("The Unity ScrollRect Component lacks an interface for setting the prototype prefab of the scrolling view. " +
                "We strictly require that the Viewport must be attached to the prefab prototype to be created, and this prototype must be an IWidget");
        }

        /// <summary>Create a single row using the existing template geometry.</summary>
        /// <param name="scroll">Parent list.</param>
        /// <param name="prefab">Authored row template.</param>
        /// <param name="element">Row model.</param>
        /// <returns>The created row to retain until removal.</returns>
        private IWidget Add(ScrollRect scroll, GameObject prefab, VM element)
        {
            var itemGo = GameObject.Instantiate(prefab);
            if (!itemGo)
                throw new System.NullReferenceException();

            itemGo.gameObject.SetActive(true);
           
            itemGo.transform.SetParent(scroll.content, true);
            itemGo.transform.localScale = Vector3.one;
            itemGo.transform.position = Vector3.zero;
            itemGo.transform.eulerAngles = Vector3.zero;

            var widget = itemGo.GetComponent<IWidget>();
            if (element)
                widget.Ref(element);

            return widget;
        }

        /// <summary>Release one owned clone independently of its sibling index.</summary>
        /// <param name="row">Clone originally instantiated by this list.</param>
        private static void Remove(IWidget row)
        {
            if (row)
            {
                var model = row.GetVM();
                if (model)
                    row.Unref(model);

                GameObject.Destroy(row.gameObject);
            }
        }
    }

    [Binding(typeof(RectTransform))]
    public class SyncGroup : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is RectTransform c)
            {
                if (value is IContainer container)
                {
                    for (int index = 0; index < c.childCount; index++)
                    {
                        var child = c.GetChild(index);
                        if (child)
                        {
                            var widget = child.GetComponent<IWidget>();
                            if (!widget)
                                throw new System.NullReferenceException($"{child.gameObject.name} Missing component IWidget");

                            widget.Ref(container.GetAt(index));
                        }
                    }
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {component.gameObject} failure " +
                        $"Invalid cast {value.GetType()} to IContainer");
                }
            }
            else
            {
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [Button] do not match");
            }
        }

        public void UnSync(Property property)
        {
            foreach (var component in property.components)
            {
                if (component is RectTransform c)
                {
                    for (int index = 0; index < c.childCount; index++)
                    {
                        var child = c.GetChild(index);
                        if (child)
                        {
                            var widget = child.GetComponent<IWidget>();
                            if (!widget)
                                throw new System.NullReferenceException($"{child.gameObject.name} Missing component IWidget");

                            var vm = widget.GetVM();
                            if (vm)
                                widget.Unref(vm);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// metadata sync factory
    /// </summary>
    public class MetadataSyncFactory
    {
        protected static readonly MetadataSyncFactory instance = new MetadataSyncFactory();

        /// <summary>
        /// metadata sync factory singleton
        /// </summary>
        /// <returns></returns>
        public static MetadataSyncFactory GetSingleton()
        {
            return instance;
        }

        /// <summary>
        /// all sync action factorys
        /// </summary>
        protected readonly Dictionary<string, ISyncAction> factorys = new Dictionary<string, ISyncAction>();

        /// <summary>
        /// 
        /// </summary>
        public MetadataSyncFactory()
        {
            System.Type[] regTypes = new System.Type[]
            {
                typeof(SyncVisible),
                typeof(SyncAlpha),
                typeof(SyncText),
                typeof(SyncImage),
                typeof(SyncImageAmount),
                typeof(SyncSprite),
                typeof(SyncRawImage),
                typeof(SyncDate),
                typeof(SyncScale),
                typeof(SyncSizeDelta),
                typeof(SyncPosition),
                typeof(SyncEulerAngles),
                typeof(SyncSlider),
                typeof(SyncToggle),
                typeof(SyncScrollbar),
                typeof(SyncMetadata),
                typeof(SyncClick),
                typeof(SyncInteractable),
                typeof(SyncRaycast),
                typeof(SyncSortingOrder),
                typeof(SyncColor),
                typeof(SyncLocalPosition),
                typeof(SyncAnimator),
                typeof(SyncScrollRect),
                typeof(SyncGroup),
#if !USE_OLD_TEXT
                typeof(SyncTextMeshPro)
#endif
            };

            foreach(var type in regTypes)
            {
                var action = (ISyncAction)System.Activator.CreateInstance(type);
                Register(type.Name, action);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public ISyncAction GetAction(string typeName)
        {
            if (!factorys.ContainsKey(typeName))
                throw new System.NullReferenceException($"no implement sync action by type {typeName}");

            return factorys[typeName];
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="syncAction"></param>
        public void Register(string typeName, ISyncAction syncAction)
        {
            if (!factorys.ContainsKey(typeName))
                factorys.Add(typeName, syncAction);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="syncAction"></param>
        public void Unregister(string typeName)
        {
            if (factorys.ContainsKey(typeName))
                factorys.Remove(typeName);
        }
    }
}
