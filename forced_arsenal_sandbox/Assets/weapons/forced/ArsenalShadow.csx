// Owns the local first-person shadow silhouette proxy because the viewer hierarchy is excluded from shadow passes.
public sealed class LocalWeaponShadow
{
    private GameObject proxy;
    private GameObject target;

    public void Clear()
    {
        if (proxy.IsValid()) proxy.Destroy();
        proxy = null;
        target = null;
    }

    public void Sync(GameObject viewModel, GameObject worldModel, string displayName)
    {
        if (!viewModel.IsValid() || !viewModel.Active || !worldModel.IsValid() ||
            !worldModel.Active || !worldModel.Tags.Has("viewer"))
        {
            if (proxy.IsValid()) Clear();
            return;
        }

        if (!proxy.IsValid() || target != worldModel)
        {
            Clear();
            target = worldModel;
            proxy = new GameObject(true, displayName + " local shadow");
            proxy.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;
            proxy.WorldTransform = worldModel.WorldTransform;

            foreach (var part in worldModel.GetComponentsInChildren<MeshComponent>())
                AddPart(part.Model, part.WorldTransform);
            foreach (var part in worldModel.GetComponentsInChildren<ModelRenderer>())
                AddPart(part.Model, part.WorldTransform);
        }

        proxy.WorldTransform = worldModel.WorldTransform;
    }

    private void AddPart(Model model, Transform transform)
    {
        if (model == null) return;
        var obj = new GameObject(true, "Silhouette");
        obj.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;
        obj.Parent = proxy;
        obj.WorldTransform = transform;
        var renderer = obj.Components.Create<ModelRenderer>();
        renderer.Model = model;
        renderer.RenderType = ModelRenderer.ShadowRenderType.ShadowsOnly;
    }
}
