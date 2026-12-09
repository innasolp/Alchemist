using Data.Extensions;

namespace ShopImport.Product.Data;

public partial class Brand : IEntity<int>, IAddedTsEntity { }

public partial class Component : IEntity<int>, IAddedTsEntity { }

public partial class ComponentGroup :  IAddedTsEntity, IUpdatedTsEntity{ }
public partial class Country : IEntity<short>, IAddedTsEntity { }
public partial class ProductComponent : IAddedTsEntity, IUpdatedTsEntity { }
public partial class Product : IEntity<long>, IAddedTsEntity, IUpdatedTsEntity { }
public partial class ProductType : IEntity<short> , IAddedTsEntity{ }
public partial class PurposeType : IEntity<short>, IAddedTsEntity { }
public partial class Shop : IEntity<int>, IAddedTsEntity, IUpdatedTsEntity { }
public partial class ShopCategory : IAddedTsEntity, IUpdatedTsEntity, IMaterialPathEntity, IParent { }
public partial class ShopProduct :  IAddedTsEntity, IUpdatedTsEntity { }
public partial class ShopProductCategory : IAddedTsEntity, IUpdatedTsEntity { }
public partial class PurposeComponentGroup : IAddedTsEntity, IUpdatedTsEntity { }
public partial class ProductPurpose : IAddedTsEntity, IUpdatedTsEntity { }

public partial class ShopSettings : IAddedTsEntity, IUpdatedTsEntity { }

public partial class Currency:IEntity<short>, IAddedTsEntity { }

public partial class ShopProductPrice :  IAddedTsEntity, IUpdatedTsEntity { }